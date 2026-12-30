using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Domain.Ai;
using Core.Domain.Bookings;
using Core.Domain.Chat;
using Core.Domain.CheckIns;
using Core.Domain.Comeback;
using Core.Domain.Common;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Moderation;
using Core.Domain.Notifications;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// Demo seed B, the services side (SB.Y, #218), for Iron Forge only. Runs after <see cref="DemoBookingSeeder"/> and adds:
/// bookings in every one of the eight statuses (at least two each), 100 General channel messages, six report cases in
/// different states, two finished assistant chats, escalations in every state and one finished Comeback campaign with
/// holdout results. The check-ins, points, shop and partnership half of seed B is #237 and lives elsewhere.
/// <para>
/// Every row has a stable id (<see cref="DemoIds.For"/>), so a second run adds nothing and rows staff changed stay as they
/// are. A block whose prerequisites are missing (no demo service, no active member) is skipped, never half written.
/// </para>
/// </summary>
public static class DemoSeedBSeeder
{
    public const int GeneralMessageCount = 100;

    private const string Author = "DemoSeed";

    private static readonly string[] ChatLines =
    [
        "Good morning everyone, the weights floor is quiet right now.",
        "Anyone up for the evening HIIT class today?",
        "I just hit a new deadlift PR, 140 kg!",
        "Does anyone know if the sauna is open on Fridays?",
        "Thanks for the help with my squat form yesterday.",
        "New week, new streak. Let's go.",
        "The studio is free at 12 if anyone wants to stretch.",
        "Who is joining the challenge this month?",
        "Reminder: bring a towel, the front desk ran out.",
        "Great class today, the coach pushed us hard.",
        "Looking for a training buddy for early mornings.",
        "Is the leg press machine fixed yet?",
        "Protein shake after the session anyone?",
        "Just booked a personal training slot for tomorrow.",
        "The new playlist in the studio is awesome.",
        "Tip: warm up properly before heavy sets.",
        "Rest day today, going for a long walk instead.",
        "Congrats to everyone who finished the weekly challenge!",
        "Can someone spot me on bench in ten minutes?",
        "The showers were really clean today, thank you team.",
        "Morning crew, see you at 6.",
        "Anyone tried the rowing machine intervals?",
        "I moved my booking to the afternoon class.",
        "Feeling sore but happy after leg day.",
        "Don't forget to check in at the door.",
    ];

    public static async Task<DemoSeedResult> RunAsync(
        CoreDbContext db, ITenantScope tenant, DateTimeOffset now, ILogger logger, CancellationToken cancellationToken = default)
    {
        using var _ = tenant.Bypass("demo seed B");

        var gym = DemoIds.Gyms[0];
        var gymId = DemoIds.GymId(gym);
        Guid UserId(string email) => DemoIds.For($"user:{email}");
        var adminId = UserId(DemoIds.StaffEmail(gym, "admin"));
        var managerId = UserId(DemoIds.StaffEmail(gym, "manager"));
        var coachId = UserId(DemoIds.StaffEmail(gym, "coach"));
        var frontId = UserId(DemoIds.StaffEmail(gym, "frontdesk"));

        var workspace = await db.Workspaces.AsNoTracking().SingleOrDefaultAsync(w => w.Id == gymId, cancellationToken);
        var zone = GymTime.ResolveZone(workspace?.TimeZone);
        var hiitId = DemoIds.For("service:forge:hiit");
        var ptId = DemoIds.For("service:forge:pt");
        var servicesExist = await db.Services.IgnoreQueryFilters().CountAsync(s => s.Id == hiitId || s.Id == ptId, cancellationToken) == 2;

        // Active members by number (1-based). Member 1 and 2 are the demo accounts: they get no seeded chat or bookings.
        var wanted = Enumerable.Range(1, gym.MemberCount).ToDictionary(n => n, n => UserId(DemoIds.MemberEmail(gym, n)));
        var activeIds = (await db.WorkspaceMemberships.IgnoreQueryFilters()
                .Where(m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active && wanted.Values.Contains(m.UserId))
                .Select(m => m.UserId).ToListAsync(cancellationToken))
            .ToHashSet();
        var staffActive = await db.WorkspaceMemberships.IgnoreQueryFilters().CountAsync(
            m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active
                && (m.UserId == adminId || m.UserId == managerId || m.UserId == coachId || m.UserId == frontId), cancellationToken);
        if (!zone.IsSuccess || !servicesExist || staffActive < 4 || activeIds.Count < 25)
        {
            logger.LogWarning("Demo seed B skipped: the demo gym needs its time zone, its demo services, four staff and 25 active members.");
            return new DemoSeedResult(0, 0);
        }

        var timeZone = zone.Value!;
        Guid? Member(int n) => activeIds.Contains(wanted[n]) ? wanted[n] : null;
        Guid M(int n) => wanted[n];

        var created = 0;
        var existing = 0;

        async Task Add<T>(IEnumerable<T> rows) where T : Entity
        {
            var list = rows.ToList();
            var ids = list.Select(r => r.Id).ToList();
            var present = (await db.Set<T>().IgnoreQueryFilters().Where(r => ids.Contains(r.Id)).Select(r => r.Id)
                .ToListAsync(cancellationToken)).ToHashSet();
            var missing = list.Where(r => !present.Contains(r.Id)).ToList();
            db.Set<T>().AddRange(missing);
            created += missing.Count;
            existing += present.Count;
        }

        var today = GymTime.Today(now, timeZone);

        // ---- 1. Bookings in every status -----------------------------------------------------------------------------
        var space = await db.Spaces.IgnoreQueryFilters().Where(s => s.WorkspaceId == gymId).Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        Session NewSession(string key, int dayOffset, int hour, Guid serviceId, int capacity, SessionStatus status, bool isClass)
        {
            var start = GymTime.ToUtcLenient(today.AddDays(dayOffset), new TimeOnly(hour, 0), timeZone);
            return new Session
            {
                Id = DemoIds.For($"session:forge:seedb:{key}"), WorkspaceId = gymId, ServiceId = serviceId, CoachUserId = coachId,
                SpaceId = isClass ? space : null, StartsAt = start, EndsAt = start.AddMinutes(60), Capacity = capacity,
                Status = status, CreatedBy = Author,
            };
        }

        var pastClass = NewSession("past-class", -3, 12, hiitId, 12, SessionStatus.Done, isClass: true);
        var pastPt1 = NewSession("past-pt-1", -4, 13, ptId, 1, SessionStatus.Done, isClass: false);
        var pastPt2 = NewSession("past-pt-2", -5, 13, ptId, 1, SessionStatus.Done, isClass: false);
        var pastPt3 = NewSession("past-pt-3", -6, 13, ptId, 1, SessionStatus.Done, isClass: false);
        var nextPt = NewSession("next-pt", 1, 12, ptId, 1, SessionStatus.Scheduled, isClass: false);
        var nextClass = NewSession("next-class", 2, 12, hiitId, 12, SessionStatus.Scheduled, isClass: true);
        await Add(new[] { pastClass, pastPt1, pastPt2, pastPt3, nextPt, nextClass });

        Booking Book(Session s, int member, BookingStatus status, Guid? decidedBy = null)
            => new()
            {
                Id = DemoIds.For($"booking:seedb:{s.Id}:{member}:{status}"), WorkspaceId = gymId, SessionId = s.Id,
                MemberUserId = M(member), Status = status, DecidedByUserId = decidedBy,
                DecidedAt = decidedBy is null ? null : s.StartsAt.AddDays(-1), CreatedBy = Author,
            };

        var bookings = new List<Booking>
        {
            Book(pastClass, 13, BookingStatus.Attended), Book(pastClass, 14, BookingStatus.Attended),
            Book(pastClass, 15, BookingStatus.Attended), Book(pastClass, 16, BookingStatus.NoShow),
            Book(pastClass, 17, BookingStatus.NoShow), Book(pastClass, 18, BookingStatus.Cancelled, adminId),
            Book(pastClass, 22, BookingStatus.Cancelled, adminId),
            Book(pastPt1, 19, BookingStatus.Attended, managerId), Book(pastPt2, 20, BookingStatus.NoShow, managerId),
            Book(pastPt3, 21, BookingStatus.Attended, managerId),
            Book(nextPt, 22, BookingStatus.Rejected, managerId), Book(nextPt, 13, BookingStatus.Rejected, managerId),
            Book(nextPt, 15, BookingStatus.Withdrawn), Book(nextPt, 16, BookingStatus.Withdrawn),
            Book(nextPt, 17, BookingStatus.Approved, managerId),
            Book(nextClass, 18, BookingStatus.CancelRequested, adminId), Book(nextClass, 19, BookingStatus.CancelRequested, adminId),
            Book(nextClass, 20, BookingStatus.Cancelled, adminId),
            Book(nextClass, 21, BookingStatus.Approved), Book(nextClass, 22, BookingStatus.Approved),
        };
        bookings.RemoveAll(b => !activeIds.Contains(b.MemberUserId));
        await Add(bookings);

        // ---- 2. General channel: 100 messages over the last week ---------------------------------------------------
        var general = await db.Conversations.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.WorkspaceId == gymId && c.Type == ConversationType.GymChannel, cancellationToken);
        if (general is null)
        {
            general = new Conversation
            {
                Id = DemoIds.For("conversation:forge:general"), WorkspaceId = gymId, Type = ConversationType.GymChannel,
                Name = "General", CreatedBy = Author,
            };
            db.Conversations.Add(general);
            created++;
        }
        else
        {
            existing++;
        }

        var chatMembers = Enumerable.Range(3, gym.MemberCount - 2).Where(n => Member(n) is not null).ToList();
        var senders = chatMembers.Select(M).Concat([coachId, frontId]).ToList();
        var messages = new List<Message>();
        for (var i = 0; i < GeneralMessageCount; i++)
        {
            // Mostly members; the coach and the front desk speak now and then.
            var sender = i % 17 == 5 ? coachId : i % 23 == 7 ? frontId : M(chatMembers[i * 7 % chatMembers.Count]);
            var sentAt = now.AddMinutes(-(GeneralMessageCount - i) * 95 - i % 7);
            var status = i is 55 or 70 ? MessageStatus.Hidden : i is 20 or 80 ? MessageStatus.Deleted : MessageStatus.Sent;
            messages.Add(new Message
            {
                Id = DemoIds.For($"message:forge:general:{i}"), WorkspaceId = gymId, ConversationId = general.Id,
                SenderUserId = sender, Body = ChatLines[i % ChatLines.Length] + (i >= ChatLines.Length ? $" ({i + 1})" : string.Empty),
                Status = status, SentAt = sentAt, DeletedAt = status == MessageStatus.Deleted ? sentAt.AddMinutes(3) : null,
                CreatedBy = Author,
            });
        }

        await Add(messages);

        var present = (await db.ConversationParticipants.IgnoreQueryFilters().Where(p => p.ConversationId == general.Id)
            .Select(p => p.UserId).ToListAsync(cancellationToken)).ToHashSet();
        var joined = now.AddDays(-8);
        foreach (var sender in senders.Distinct().Where(s => !present.Contains(s)))
        {
            db.ConversationParticipants.Add(new ConversationParticipant
            {
                ConversationId = general.Id, UserId = sender, WorkspaceId = gymId, JoinedAt = joined,
            });
            created++;
        }

        // ---- 3. Six report cases in different states -----------------------------------------------------------------
        var postsAuthor = M(chatMembers[0]);
        Post NewPost(string key, int author, string caption, PostStatus status, PostHiddenReason? reason = null, int comments = 0)
            => new()
            {
                Id = DemoIds.For($"post:forge:seedb:{key}"), WorkspaceId = gymId, AuthorUserId = M(author), Type = PostType.Post,
                Caption = caption, Status = status, HiddenReason = reason, CommentCount = comments, CreatedBy = Author,
            };

        var reportedPost = NewPost("inappropriate", chatMembers[3], "Buy followers cheap, message me for the link.", PostStatus.Published);
        var hiddenPost = NewPost("hidden", chatMembers[4], "This gym is useless and so are its coaches.", PostStatus.Hidden, PostHiddenReason.Moderation);
        var thread = NewPost("thread", chatMembers[5], "Anyone want to share their favourite leg day routine?", PostStatus.Published, comments: 2);
        await Add(new[] { reportedPost, hiddenPost, thread });

        var harassingComment = new Comment
        {
            Id = DemoIds.For("comment:forge:seedb:harassment"), WorkspaceId = gymId, PostId = thread.Id,
            AuthorUserId = M(chatMembers[6]), Body = "Nobody wants your advice, just stop posting.", CreatedBy = Author,
        };
        var fineComment = new Comment
        {
            Id = DemoIds.For("comment:forge:seedb:fine"), WorkspaceId = gymId, PostId = thread.Id,
            AuthorUserId = M(chatMembers[7]), Body = "Squats first, then lunges. Works for me!", CreatedBy = Author,
        };
        await Add(new[] { harassingComment, fineComment });

        var spamMessage = messages[40];
        var hiddenMessage = messages[55];

        ReportCase NewCase(string key, ReportTargetType type, Guid target, Guid owner, ReportCaseStatus status, int reports, int ageDays)
            => new()
            {
                Id = DemoIds.For($"reportcase:forge:{key}"), WorkspaceId = gymId, TargetType = type, ReportedUserId = owner,
                PostId = type == ReportTargetType.Post ? target : null,
                CommentId = type == ReportTargetType.Comment ? target : null,
                MessageId = type == ReportTargetType.Message ? target : null,
                Status = status, ReportCount = reports, FirstReportedAt = now.AddDays(-ageDays),
                ResolvedAt = status is ReportCaseStatus.Resolved or ReportCaseStatus.Dismissed ? now.AddDays(-ageDays + 1) : null,
                ResolvedByUserId = status is ReportCaseStatus.Resolved or ReportCaseStatus.Dismissed ? managerId : null,
                CreatedBy = Author,
            };

        var cases = new (ReportCase Case, string? Text, ReportReason Reason, int[] Reporters)[]
        {
            (NewCase("open-message", ReportTargetType.Message, spamMessage.Id, spamMessage.SenderUserId, ReportCaseStatus.Open, 2, 1),
                spamMessage.Body, ReportReason.Spam, [8, 9]),
            (NewCase("open-post", ReportTargetType.Post, reportedPost.Id, reportedPost.AuthorUserId, ReportCaseStatus.Open, 1, 2),
                reportedPost.Caption, ReportReason.Inappropriate, [10]),
            (NewCase("review-comment", ReportTargetType.Comment, harassingComment.Id, harassingComment.AuthorUserId,
                ReportCaseStatus.InReview, 3, 3), harassingComment.Body, ReportReason.Harassment, [8, 10, 11]),
            (NewCase("resolved-post", ReportTargetType.Post, hiddenPost.Id, hiddenPost.AuthorUserId, ReportCaseStatus.Resolved, 2, 5),
                hiddenPost.Caption, ReportReason.Harassment, [9, 11]),
            (NewCase("resolved-message", ReportTargetType.Message, hiddenMessage.Id, hiddenMessage.SenderUserId,
                ReportCaseStatus.Resolved, 1, 4), hiddenMessage.Body, ReportReason.Inappropriate, [12]),
            (NewCase("dismissed-comment", ReportTargetType.Comment, fineComment.Id, fineComment.AuthorUserId,
                ReportCaseStatus.Dismissed, 1, 6), fineComment.Body, ReportReason.Other, [13]),
        };
        await Add(cases.Select(c => c.Case));
        await Add(cases.SelectMany(c => c.Reporters.Where(r => activeIds.Contains(M(r))).Select((r, k) => new Report
        {
            Id = DemoIds.For($"report:forge:{c.Case.Id}:{r}"), WorkspaceId = gymId, CaseId = c.Case.Id, ReporterUserId = M(r),
            Reason = c.Reason, Details = k == 0 ? "Please have a look, this is not okay." : null, ReportedTextCopy = c.Text,
            CreatedBy = Author,
        })));

        ModerationAction Act(string key, ReportCase c, ModerationActionType type, Guid by, string? note)
            => new()
            {
                Id = DemoIds.For($"moderation:forge:{key}"), WorkspaceId = gymId, CaseId = c.Id, ActionByUserId = by,
                Action = type, Note = note, CreatedBy = Author,
            };

        await Add(new[]
        {
            Act("review-note", cases[2].Case, ModerationActionType.Note, managerId, "Talking to both members before deciding."),
            Act("post-hide", cases[3].Case, ModerationActionType.HideContent, managerId, "Insulting the staff."),
            Act("post-warn", cases[3].Case, ModerationActionType.WarnMember, managerId, "First warning sent."),
            Act("message-hide", cases[4].Case, ModerationActionType.HideContent, managerId, "Off topic and rude."),
            Act("comment-dismiss", cases[5].Case, ModerationActionType.Dismiss, managerId, "Nothing wrong with this comment."),
        });

        // ---- 4. Assistant chats and escalations ----------------------------------------------------------------------
        AssistantConversation Chat(string key, int member, string title, AssistantThreadStatus status)
            => new()
            {
                Id = DemoIds.For($"assistant:forge:{key}"), WorkspaceId = gymId, UserId = M(member), Title = title, Status = status,
                CreatedBy = Author,
            };

        var hoursChat = Chat("hours", 7, "When is the gym open?", AssistantThreadStatus.Closed);
        var cancelChat = Chat("cancel", 8, "How do I cancel a booking?", AssistantThreadStatus.Closed);
        var openEscChat = Chat("esc-open", 9, "Can I freeze my membership while travelling?", AssistantThreadStatus.Escalated);
        var answeredEscChat = Chat("esc-answered", 10, "Do you offer a student discount?", AssistantThreadStatus.Escalated);
        var closedEscChat = Chat("esc-closed", 11, "Can my friend join my training session?", AssistantThreadStatus.Escalated);
        await Add(new[] { hoursChat, cancelChat, openEscChat, answeredEscChat, closedEscChat });

        var chatMessages = new List<AssistantMessage>();
        AssistantMessage Say(AssistantConversation c, string key, AssistantMessageRole role, string text, int ageDays, int minute,
            decimal? score = null)
        {
            var message = new AssistantMessage
            {
                Id = DemoIds.For($"assistantmessage:forge:{c.Id}:{key}"), WorkspaceId = gymId, ConversationId = c.Id, Role = role,
                Content = text, TopScore = score, CreatedAt = now.AddDays(-ageDays).AddMinutes(minute),
                Model = role == AssistantMessageRole.Assistant ? "demo-assistant" : null,
                PromptTokens = role == AssistantMessageRole.Assistant ? 420 : null,
                CompletionTokens = role == AssistantMessageRole.Assistant ? 85 : null,
            };
            chatMessages.Add(message);
            return message;
        }

        Say(hoursChat, "q1", AssistantMessageRole.User, "When is the gym open?", 9, 0);
        Say(hoursChat, "a1", AssistantMessageRole.Assistant, "We are open every day from 6:00 to 22:00. Staff are at the front desk until 21:00.", 9, 1, 0.86m);
        Say(hoursChat, "q2", AssistantMessageRole.User, "Great, thanks!", 9, 2);
        Say(hoursChat, "a2", AssistantMessageRole.Assistant, "You're welcome. Enjoy your workout!", 9, 3, 0.74m);

        Say(cancelChat, "q1", AssistantMessageRole.User, "How do I cancel a booking?", 8, 0);
        Say(cancelChat, "a1", AssistantMessageRole.Assistant,
            "Open Bookings, pick the session and tap Cancel. Inside the cancel window your request goes to staff.", 8, 1, 0.82m);
        Say(cancelChat, "q2", AssistantMessageRole.User, "Perfect, that is what I needed.", 8, 2);
        Say(cancelChat, "a2", AssistantMessageRole.Assistant, "Happy to help.", 8, 3, 0.7m);

        var openQuestion = Say(openEscChat, "q1", AssistantMessageRole.User, "Can I freeze my membership while travelling?", 2, 0);
        Say(openEscChat, "a1", AssistantMessageRole.Assistant,
            "I could not find this in our policies, so I can ask the staff for you.", 2, 1, 0.31m);
        var answeredQuestion = Say(answeredEscChat, "q1", AssistantMessageRole.User, "Do you offer a student discount?", 5, 0);
        Say(answeredEscChat, "a1", AssistantMessageRole.Assistant, "I am not sure. Let me pass this to the staff.", 5, 1, 0.28m);
        var staffAnswer = Say(answeredEscChat, "s1", AssistantMessageRole.Staff,
            "Yes, students get 15% off the monthly plan with a valid card. Ask the front desk.", 4, 0);
        var closedQuestion = Say(closedEscChat, "q1", AssistantMessageRole.User, "Can my friend join my training session?", 7, 0);
        Say(closedEscChat, "a1", AssistantMessageRole.Assistant, "I could not find the answer. Do you want staff to look at it?", 7, 1, 0.35m);
        await Add(chatMessages);

        EscalationRequest Escalation(AssistantConversation c, AssistantMessage question, EscalationCause cause, EscalationState status,
            string? draft, Guid? answer, int ageDays)
            => new()
            {
                Id = DemoIds.For($"escalation:forge:{c.Id}"), WorkspaceId = gymId, ConversationId = c.Id, RequestedByUserId = c.UserId,
                QuestionMessageId = question.Id, Reason = cause, Status = status,
                AssignedToUserId = status == EscalationState.Open ? null : managerId, DraftReply = draft, AnswerMessageId = answer,
                AnsweredAt = answer is null ? null : now.AddDays(-ageDays), CreatedBy = Author,
            };

        await Add(new[]
        {
            Escalation(openEscChat, openQuestion, EscalationCause.LowConfidence, EscalationState.Open,
                "Memberships can be frozen for up to 30 days. Please ask the front desk to set it up.", null, 2),
            Escalation(answeredEscChat, answeredQuestion, EscalationCause.LowConfidence, EscalationState.Answered,
                "We do not have a student plan.", staffAnswer.Id, 4),
            Escalation(closedEscChat, closedQuestion, EscalationCause.UserAsked, EscalationState.Closed, null, null, 6),
        });

        var chatOwner = new[] { hoursChat, cancelChat, openEscChat, answeredEscChat, closedEscChat }.ToDictionary(c => c.Id, c => c.UserId);
        var usage = chatMessages.Where(m => m.Role == AssistantMessageRole.Assistant).Select(m => new AiUsageLog
        {
            Id = DemoIds.For($"aiusage:forge:{m.Id}"), WorkspaceId = gymId, UserId = chatOwner[m.ConversationId],
            Feature = AiUsageFeature.Assistant, Model = "demo-assistant", PromptTokens = m.PromptTokens ?? 0,
            CompletionTokens = m.CompletionTokens ?? 0, CostUsd = 0.0004m, LatencyMs = 900 + m.Content.Length * 3, Success = true,
            CreatedAt = m.CreatedAt,
        }).ToList();
        await Add(usage);

        // ---- 5. One finished Comeback campaign with holdout results --------------------------------------------------
        var rule = new ComebackRule
        {
            Id = DemoIds.For("comebackrule:forge:two-weeks"), WorkspaceId = gymId, Name = "Two weeks away",
            InactiveDays = 14, MinStreakWeeks = 2, LookbackDays = 56, CooldownDays = 30, HoldoutPercent = 20, IsEnabled = true,
            MessageTemplate = "Hi {name}, we miss you at Iron Forge! Come back this week and keep your streak going.",
            CreatedBy = Author,
        };
        await Add(new[] { rule });

        // Eight members got the message, two were held out. Two return outcomes of each kind on both sides.
        var comeback = new[] { 23, 24, 25, 26, 27, 28, 29, 30, 9, 10 }.Where(n => n <= gym.MemberCount).ToList();
        var comebackIds = comeback.Select(M).ToList();
        var firstDate = today.AddDays(-45 - comeback.Count);
        var checkIns = await db.CheckIns.IgnoreQueryFilters()
            .Where(c => c.WorkspaceId == gymId && c.Status == CheckInStatus.Accepted && comebackIds.Contains(c.UserId) && c.LocalDate >= firstDate)
            .Select(c => new { c.Id, c.UserId, c.LocalDate }).ToListAsync(cancellationToken);
        var newCheckIns = new List<CheckIn>();

        Guid CheckInAt(Guid user, DateOnly date)
        {
            var found = checkIns.FirstOrDefault(c => c.UserId == user && c.LocalDate == date);
            if (found is not null)
                return found.Id;
            var id = DemoIds.For($"checkin:comeback:{user}:{date:yyyyMMdd}");
            newCheckIns.Add(new CheckIn
            {
                Id = id, WorkspaceId = gymId, UserId = user, LocalDate = date, Status = CheckInStatus.Accepted, Method = CheckInMethod.Qr,
                CheckedInAt = GymTime.ToUtcLenient(date, new TimeOnly(18, 0), timeZone), CreatedBy = Author,
            });
            return id;
        }

        // The dates move with today, so a case that is already stored is never rebuilt: its check-ins would get new ids.
        var storedCaseUsers = (await db.ComebackCases.IgnoreQueryFilters()
            .Where(c => c.WorkspaceId == gymId && c.RuleId == rule.Id).Select(c => c.UserId).ToListAsync(cancellationToken)).ToHashSet();
        var returned = new[] { true, true, true, true, true, false, false, false, true, false };
        var cases2 = new List<ComebackCase>();
        var notices = new List<Notification>();
        var recipients = new List<UserNotification>();
        for (var i = 0; i < comeback.Count; i++)
        {
            var user = M(comeback[i]);
            if (!activeIds.Contains(user) || storedCaseUsers.Contains(user))
                continue;
            var holdout = i >= 8;
            var lastDate = today.AddDays(-45 - i);
            var detected = now.AddDays(-31);
            var approved = detected.AddDays(1);
            Guid? noticeId = null;
            if (!holdout)
            {
                noticeId = DemoIds.For($"notification:forge:comeback:{user}");
                notices.Add(new Notification
                {
                    Id = noticeId.Value, Title = "We miss you!", Body = rule.MessageTemplate.Replace("{name}", "friend"),
                    Type = NotificationType.Info, Channels = NotificationChannel.Internal, TargetScope = TargetScope.ByUser,
                    EntityType = "ComebackCase", SentAt = approved, WorkspaceId = gymId, CreatedByUserId = adminId, CreatedBy = Author,
                });
                recipients.Add(new UserNotification
                {
                    Id = DemoIds.For($"usernotification:forge:comeback:{user}"), NotificationId = noticeId.Value, WorkspaceId = gymId,
                    UserId = user, DeliveredAt = approved, IsRead = returned[i], ReadAt = returned[i] ? approved.AddHours(5) : null,
                });
            }

            Guid? returnId = returned[i] ? CheckInAt(user, GymTime.Today(approved.AddDays(2 + i % 6), timeZone)) : null;
            CheckInAt(user, lastDate);
            cases2.Add(new ComebackCase
            {
                Id = DemoIds.For($"comebackcase:forge:{user}"), WorkspaceId = gymId, UserId = user, RuleId = rule.Id,
                DetectedAt = detected, LastCheckInDate = lastDate,
                StudyGroup = holdout ? ComebackStudyGroup.Holdout : ComebackStudyGroup.Treatment,
                Status = returned[i] ? ComebackCaseStatus.Returned : ComebackCaseStatus.NotReturned,
                ApprovedByUserId = adminId, ApprovedAt = approved, NotificationId = noticeId,
                TrackingEndsAt = approved.AddDays(14), ReturnCheckInId = returnId, CreatedBy = Author,
            });
        }

        await Add(newCheckIns);
        await Add(notices);
        await Add(recipients);
        await Add(cases2);

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo seed B (services side): {Created} rows added.", created);
        return new DemoSeedResult(created, existing);
    }
}
