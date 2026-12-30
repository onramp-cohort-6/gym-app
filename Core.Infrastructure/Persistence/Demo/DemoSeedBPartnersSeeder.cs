using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Domain.Ai;
using Core.Domain.Chat;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Notifications;
using Core.Domain.Points;
using static Core.Infrastructure.Persistence.Demo.DemoSeedBSupport;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// Demo seed B, the train-together side (#237), for Iron Forge only. Runs after <see cref="DemoSeedBMembersSeeder"/> and adds:
/// partner profiles (goals, level, preferred times, "looking for a partner") for 22 members, nine train-together requests in all
/// five states, three partnerships (two active, one ended) each with its direct chat and messages, the Training Buddy badge for
/// the six partners, the notices that go with the requests, and buddy suggestions in all four states.
/// <para>
/// The demo member (1) has an open request to answer and one they sent, so both sides of the feature can be tried live.
/// Every row has a stable id (<see cref="DemoIds.For"/>), so a second run adds nothing; a profile field a member already filled in
/// is never overwritten. A block whose prerequisites are missing is skipped, never half written.
/// </para>
/// </summary>
public static class DemoSeedBPartnersSeeder
{
    private static readonly string[] Goals =
    [
        "Build muscle", "Lose weight", "Improve endurance", "Get stronger", "Stay consistent", "Train for a 10 km race",
    ];

    // day (0 = Sunday), from, to
    private static readonly (int Day, string From, string To)[][] TimePatterns =
    [
        [(1, "18:00", "20:00"), (3, "18:00", "20:00"), (5, "17:00", "19:00")],
        [(2, "06:30", "08:00"), (4, "06:30", "08:00"), (6, "09:00", "11:00")],
        [(1, "12:00", "13:30"), (3, "12:00", "13:30")],
        [(0, "10:00", "12:00"), (6, "10:00", "12:00"), (3, "19:00", "21:00")],
    ];

    public static async Task<DemoSeedResult> RunAsync(
        CoreDbContext db, ITenantScope tenant, DateTimeOffset now, ILogger logger, CancellationToken cancellationToken = default)
    {
        using var _ = tenant.Bypass("demo seed B partners");

        var gym = DemoIds.Gyms[0];
        var gymId = DemoIds.GymId(gym);
        Guid UserId(string email) => DemoIds.For($"user:{email}");
        var adminId = UserId(DemoIds.StaffEmail(gym, "admin"));
        var wanted = Enumerable.Range(1, gym.MemberCount).ToDictionary(n => n, n => UserId(DemoIds.MemberEmail(gym, n)));
        var memberships = await db.WorkspaceMemberships.IgnoreQueryFilters()
            .Where(m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active && wanted.Values.Contains(m.UserId))
            .Select(m => new { m.Id, m.UserId }).ToListAsync(cancellationToken);
        if (memberships.Count < 25)
        {
            logger.LogWarning("Demo seed B (partners) skipped: the demo gym needs 25 active members.");
            return new DemoSeedResult(0, 0);
        }

        var activeIds = memberships.Select(m => m.UserId).ToHashSet();
        var expiryDays = (await db.GymSettings.IgnoreQueryFilters().Where(s => s.WorkspaceId == gymId)
            .Select(s => (int?)s.PartnerRequestExpiryDays).FirstOrDefaultAsync(cancellationToken)) ?? GymSettings.DefaultPartnerRequestExpiryDays;
        Guid M(int n) => wanted[n];

        var created = 0;
        var existing = 0;
        async Task Add<T>(IEnumerable<T> rows) where T : Core.Domain.Common.Entity
        {
            var (c, e) = await AddMissingAsync(db, rows, cancellationToken);
            created += c;
            existing += e;
        }

        // ---- 1. Partner profiles: filled in only where the member has not said anything yet ----------------------------
        var profileMembers = Enumerable.Range(1, 22).ToList();
        var membershipIds = memberships.ToDictionary(m => m.UserId, m => m.Id);
        var profiles = await db.MemberProfiles.IgnoreQueryFilters().Where(p => p.WorkspaceId == gymId).ToDictionaryAsync(p => p.WorkspaceMembershipId, cancellationToken);
        foreach (var n in profileMembers.Where(n => activeIds.Contains(M(n))))
        {
            if (!profiles.TryGetValue(membershipIds[M(n)], out var profile) || profile.Goals is not null)
                continue;
            profile.Goals = Goals[(n * 5) % Goals.Length];
            profile.ExperienceLevel = (ExperienceLevel)(1 + n % 3);
            profile.PreferredTimes = "[" + string.Join(",", TimePatterns[n % TimePatterns.Length]
                .Select(t => $"{{\"day\":{t.Day},\"from\":\"{t.From}\",\"to\":\"{t.To}\"}}")) + "]";
            profile.Bio ??= n % 2 == 0 ? "Always up for a good session." : "Early riser. Let's push each other.";
            profile.LookingForPartner = n is not (3 or 4 or 7 or 8 or 11 or 12); // the six who already found a partner stop looking
            created++;
        }

        // ---- 2. Train-together requests in every state ------------------------------------------------------------------
        TrainTogetherRequest Request(string key, int from, int to, TrainTogetherStatus status, int daysAgo, string text, int? respondedDaysAgo = null,
            bool suggested = false)
        {
            var sentAt = now.AddDays(-daysAgo).AddHours(-1);
            return new TrainTogetherRequest
            {
                Id = DemoIds.For($"traintogether:forge:{key}"), WorkspaceId = gymId, RequesterUserId = M(from), TargetUserId = M(to),
                Message = text, SuggestedTime = suggested ? sentAt.AddDays(3) : null, Status = status,
                ExpiresAt = sentAt.AddDays(expiryDays), RespondedAt = respondedDaysAgo is { } r ? now.AddDays(-r) : null, CreatedBy = Author,
            };
        }

        var accepted1 = Request("accepted-3-4", 3, 4, TrainTogetherStatus.Accepted, 20, "Hi! Saw you train the same hours as me. Want to lift together?", 19);
        var accepted2 = Request("accepted-7-8", 7, 8, TrainTogetherStatus.Accepted, 14, "Looking for someone to keep me honest on leg day.", 13, suggested: true);
        var accepted3 = Request("accepted-11-12", 11, 12, TrainTogetherStatus.Accepted, 30, "Morning sessions? I am there at 6:30 most days.", 29);
        var requests = new List<TrainTogetherRequest>
        {
            accepted1, accepted2, accepted3,
            Request("pending-15-1", 15, 1, TrainTogetherStatus.Pending, 1, "Hey! We have the same goals, want to train together this week?", suggested: true),
            Request("pending-1-16", 1, 16, TrainTogetherStatus.Pending, 0, "Hi, I saw we both like early mornings. Interested?"),
            Request("pending-13-14", 13, 14, TrainTogetherStatus.Pending, 2, "Want to try a push-pull split together?"),
            Request("declined-18-19", 18, 19, TrainTogetherStatus.Declined, 6, "Care to join me for the evening class?", 5),
            Request("expired-20-21", 20, 21, TrainTogetherStatus.Expired, expiryDays + 4, "Weekend runs and a gym session, anyone?"),
            Request("cancelled-22-9", 22, 9, TrainTogetherStatus.Cancelled, 4, "Fancy a joint cardio day?"),
        };
        requests.RemoveAll(r => !activeIds.Contains(r.RequesterUserId) || !activeIds.Contains(r.TargetUserId));
        await Add(requests);

        // ---- 3. Partnerships, their chats and the messages -------------------------------------------------------------
        var lines = new[]
        {
            "Glad we matched! What time works for you?",
            "I usually come at 6:30 in the morning.",
            "Perfect, that works for me too. Tomorrow?",
            "Tomorrow it is. Chest and triceps?",
            "Sounds good. I will bring my straps.",
            "Great session today, thanks for the spot!",
            "Same time on Thursday? Back and biceps.",
            "Yes! I will book the PT slot for stretching after.",
            "Don't forget the double points weekend.",
            "Haha, already planning it. See you there.",
            "New PR on squats today, 100 kg.",
            "Beast! Next week we try for the 105.",
        };

        var storedPartnershipIds = (await db.Partnerships.IgnoreQueryFilters().Where(p => p.WorkspaceId == gymId).Select(p => p.Id).ToListAsync(cancellationToken)).ToHashSet();
        var buddies = new List<(Guid A, Guid B, DateTimeOffset At)>();
        var notices = new List<(Notification Notice, UserNotification Recipient)>();
        foreach (var (request, ended) in new[] { (accepted1, false), (accepted2, false), (accepted3, true) })
        {
            if (!requests.Contains(request))
                continue;
            var key = request.Id;
            var (a, b) = Partnership.OrderedPair(request.RequesterUserId, request.TargetUserId);
            var partnershipId = DemoIds.For($"partnership:forge:{key}");
            if (storedPartnershipIds.Contains(partnershipId))
                continue;

            var started = request.RespondedAt!.Value;
            var conversation = new Conversation
            {
                Id = DemoIds.For($"conversation:forge:direct:{key}"), WorkspaceId = gymId, Type = ConversationType.Direct,
                DirectKey = Conversation.DirectKeyFor(a, b), Status = ended ? ConversationStatus.ReadOnly : ConversationStatus.Open,
                ClosedAt = ended ? now.AddDays(-10) : null, CreatedBy = Author,
            };
            await Add(new[] { conversation });
            await Add(new[]
            {
                new Partnership
                {
                    Id = partnershipId, WorkspaceId = gymId, RequestId = request.Id, UserAId = a, UserBId = b, ConversationId = conversation.Id,
                    Status = ended ? PartnershipState.Ended : PartnershipState.Active, StartedAt = started,
                    EndedAt = ended ? now.AddDays(-10) : null, EndedByUserId = ended ? request.TargetUserId : null, CreatedBy = Author,
                },
            });

            // Messages alternate between the two partners, an hour or a day apart, the last one a few hours ago (or before the end).
            var count = ended ? 8 : 12;
            var lastAt = ended ? now.AddDays(-11) : now.AddHours(-3 - (int)(Hash($"dm:{key}") % 20));
            var firstAt = started.AddHours(1);
            var step = (lastAt - firstAt) / (count - 1);
            var messages = Enumerable.Range(0, count).Select(i => new Message
            {
                Id = DemoIds.For($"message:forge:direct:{key}:{i}"), WorkspaceId = gymId, ConversationId = conversation.Id,
                SenderUserId = i % 2 == 0 ? request.RequesterUserId : request.TargetUserId, Body = lines[(i + (int)(Hash($"line:{key}") % 3)) % lines.Length],
                Status = MessageStatus.Sent, SentAt = firstAt + step * i, CreatedBy = Author,
            }).ToList();
            await Add(messages);

            // The requester has read everything; the partner has one unread message in an active chat.
            db.ConversationParticipants.Add(new ConversationParticipant
            {
                ConversationId = conversation.Id, UserId = request.RequesterUserId, WorkspaceId = gymId, JoinedAt = started,
                LastReadAt = messages[^1].SentAt,
            });
            db.ConversationParticipants.Add(new ConversationParticipant
            {
                ConversationId = conversation.Id, UserId = request.TargetUserId, WorkspaceId = gymId, JoinedAt = started,
                LastReadAt = ended ? messages[^1].SentAt : messages[^2].SentAt.AddMinutes(1), LeftAt = null,
            });
            created += 2;

            buddies.Add((request.RequesterUserId, request.TargetUserId, started));
            notices.Add(Notice(gymId, request.TargetUserId, request.RequesterUserId, $"partner-accepted:{key}", NotificationType.Success,
                "Training partner found", "Your train-together request was accepted. Say hi in your chat!", "Partnership", partnershipId,
                started, read: true));
        }

        foreach (var r in requests.Where(r => r.Status == TrainTogetherStatus.Pending))
            notices.Add(Notice(gymId, r.RequesterUserId, r.TargetUserId, $"partner-request:{r.Id}", NotificationType.Info,
                "New train-together request", "A member would like to train with you.", "TrainTogetherRequest", r.Id, r.ExpiresAt.AddDays(-expiryDays).AddMinutes(1), read: false));
        foreach (var r in requests.Where(r => r.Status == TrainTogetherStatus.Declined))
            notices.Add(Notice(gymId, r.TargetUserId, r.RequesterUserId, $"partner-declined:{r.Id}", NotificationType.Info,
                "Request answered", "Your train-together request was declined.", "TrainTogetherRequest", r.Id, r.RespondedAt!.Value, read: true));

        // Training Buddy for both partners of every partnership.
        var buddyBadge = PointsCatalog.Badges.Single(b => b.Code == "TrainingBuddy");
        var badges = buddies.SelectMany(p => new[] { (User: p.A, p.At), (User: p.B, p.At) }).Select(x => new UserBadge
        {
            Id = DemoIds.For($"userbadge:forge:{x.User}:TrainingBuddy"), WorkspaceId = gymId, UserId = x.User, BadgeId = buddyBadge.Id,
            AwardedAt = x.At, CreatedBy = Author,
        }).ToList();
        await Add(badges);
        foreach (var b in badges)
            notices.Add(Notice(gymId, adminId, b.UserId, $"badge:TrainingBuddy:{b.UserId}", NotificationType.Success, $"New badge: {buddyBadge.Name}",
                buddyBadge.Description, "Badge", buddyBadge.Id, b.AwardedAt, read: true));
        await Add(notices.Select(x => x.Notice));
        await Add(notices.Select(x => x.Recipient));

        // ---- 4. Buddy suggestions in every state -----------------------------------------------------------------------
        BuddySuggestion Suggest(int forMember, int suggested, BuddySuggestionStatus status, decimal score, params string[] factors)
            => new()
            {
                Id = DemoIds.For($"buddysuggestion:forge:{forMember}:{suggested}"), WorkspaceId = gymId, UserId = M(forMember), SuggestedUserId = M(suggested),
                Score = score, Status = status, SharedFactors = JsonSerializer.Serialize(factors), ExpiresAt = now.AddDays(5),
                Explanation = "You look like a good match: " + string.Join("; ", factors.Select(f => char.ToLowerInvariant(f[0]) + f[1..])) + ".",
                CreatedBy = Author,
            };

        var suggestions = new[]
        {
            Suggest(1, 13, BuddySuggestionStatus.New, 0.8420m, "Both Intermediate", "Same goal: stay consistent", "on Monday and Wednesday evenings"),
            Suggest(1, 14, BuddySuggestionStatus.Viewed, 0.7710m, "Both like lifting", "Same goal: build muscle", "on Friday afternoons"),
            Suggest(1, 16, BuddySuggestionStatus.Requested, 0.7350m, "Both Intermediate", "Same goal: get stronger", "early on weekday mornings"),
            Suggest(1, 17, BuddySuggestionStatus.Dismissed, 0.6120m, "Both Beginner", "Same goal: lose weight", "on weekends"),
            Suggest(2, 5, BuddySuggestionStatus.New, 0.8890m, "Both Advanced", "Same goal: improve endurance", "early on weekday mornings"),
            Suggest(2, 10, BuddySuggestionStatus.New, 0.7040m, "Both like cardio", "Same goal: train for a 10 km race", "on Sunday mornings"),
            Suggest(2, 15, BuddySuggestionStatus.Viewed, 0.6580m, "Both Intermediate", "Same goal: stay consistent", "on Monday lunchtimes"),
            Suggest(13, 1, BuddySuggestionStatus.New, 0.8420m, "Both Intermediate", "Same goal: stay consistent", "on Monday and Wednesday evenings"),
            Suggest(13, 14, BuddySuggestionStatus.Requested, 0.7000m, "Both train in the evening", "Same goal: build muscle", "on Wednesday evenings"),
            Suggest(18, 13, BuddySuggestionStatus.Viewed, 0.6900m, "Both train in the evening", "Same goal: build muscle", "on Wednesday evenings"),
            Suggest(20, 22, BuddySuggestionStatus.Dismissed, 0.5600m, "Both Beginner", "Same goal: stay consistent", "on weekday mornings"),
        }.Where(s => activeIds.Contains(s.UserId) && activeIds.Contains(s.SuggestedUserId)).ToList();
        await Add(suggestions);

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo seed B (partners): {Created} rows added.", created);
        return new DemoSeedResult(created, existing);
    }
}
