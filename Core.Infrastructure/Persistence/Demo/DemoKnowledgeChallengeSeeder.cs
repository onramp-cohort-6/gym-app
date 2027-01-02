using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Features.Ai.Knowledge;
using Core.Domain.Ai;
using Core.Domain.Challenges;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Demo;

/// <summary>
/// Demo seed B, knowledge and challenges (SB.A2, #651), for Iron Forge only: ten short documents of invented gym rules in
/// English and Arabic, one active challenge, one active challenge the demo member joined, and one ended challenge with final
/// ranks. Rows have stable ids, so a second run adds nothing and keeps what staff changed. Challenge rows are written
/// directly and no points are written: rewards stay unpaid.
/// </summary>
public static class DemoKnowledgeChallengeSeeder
{
    private const string Author = "DemoSeed";

    private static readonly (string Key, string Title, string Language, KnowledgeSource Source, string Content)[] Documents =
    [
        ("hours", "Opening hours", "en", KnowledgeSource.Policy,
            "Iron Forge is open every day from 6:00 to 22:00. Staff are at the front desk until 21:00. On public holidays the gym opens at 8:00."),
        ("cancel", "Booking and cancelling", "en", KnowledgeSource.Policy,
            "Book a class or a coach in the Bookings tab. To cancel, open the session and tap Cancel. Inside the cancel window your request goes to staff."),
        ("freeze", "Freezing a membership", "en", KnowledgeSource.Policy,
            "A monthly membership can be frozen for up to 30 days a year, for travel or injury. Ask the front desk before the freeze starts."),
        ("discounts", "Student discount", "en", KnowledgeSource.Faq,
            "Do students get a discount? Yes, 15% off the monthly plan with a valid student card. Show the card at the front desk."),
        ("guests", "Guests and age limit", "en", KnowledgeSource.Faq,
            "Can a friend train with me? Each member may bring one guest a month. Members must be 16 or older. Ages 16 and 17 need a parent's signature."),
        ("rules-ar", "قواعد النادي", "ar", KnowledgeSource.Policy,
            "أعد الأوزان إلى مكانها بعد كل تمرين. امسح الأجهزة بعد استخدامها. الحذاء الرياضي إلزامي، ولا يُسمح بالتدريب بالصندل."),
        ("towel-ar", "المناشف والخزائن", "ar", KnowledgeSource.Policy,
            "أحضر منشفتك الخاصة إلى صالة التمرين. الخزائن للاستخدام خلال الزيارة فقط، وتُفرَّغ كل ليلة عند الإغلاق."),
        ("classes-ar", "الحصص الجماعية", "ar", KnowledgeSource.Faq,
            "متى يجب أن أصل إلى الحصة؟ قبل خمس دقائق من بدايتها. بعد مرور عشر دقائق لا يمكن الدخول حفاظًا على سلامتك."),
        ("safety-ar", "السلامة والإصابات", "ar", KnowledgeSource.Policy,
            "أخبر المدرب عن أي إصابة قبل التمرين. عند الشعور بالدوار توقّف فورًا واطلب المساعدة من موظف الاستقبال."),
        ("contact-ar", "التواصل معنا", "ar", KnowledgeSource.Text,
            "للأسئلة حول الاشتراك أو الحجز تحدّث إلى موظف الاستقبال، أو أرسل رسالة في المحادثة من داخل التطبيق."),
    ];

    /// <summary>Participants are member numbers, best first. Member 1 is the demo member.</summary>
    private static readonly (string Key, string Title, string Description, int StartDay, int EndDay, ChallengeStatus Status,
        (int Member, int Score)[] Members)[] Challenges =
    [
        ("visits", "Show up 12 times", "Check in 12 times before the challenge ends. Every accepted check-in counts.",
            -7, 21, ChallengeStatus.Active, [(3, 5), (4, 4), (7, 3), (8, 2)]),
        ("morning", "Three weeks strong", "Train as often as you can over these three weeks and climb the board.",
            -10, 11, ChallengeStatus.Active, [(5, 7), (9, 6), (1, 4), (10, 3), (11, 2)]),
        ("kickoff", "Kickoff month", "The first Iron Forge challenge: most check-ins in thirty days wins.",
            -45, -15, ChallengeStatus.Ended, [(9, 22), (3, 19), (12, 17), (1, 12), (14, 8), (15, 5)]),
    ];

    /// <param name="indexer">Null when no embedding key is set: the documents then stay Draft.</param>
    public static async Task<DemoSeedResult> RunAsync(
        CoreDbContext db, ITenantScope tenant, IKnowledgeIndexer? indexer, DateTimeOffset now, ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var gym = DemoIds.Gyms[0];
        var gymId = DemoIds.GymId(gym);
        var adminId = DemoIds.For($"user:{DemoIds.StaffEmail(gym, "admin")}");
        var documentIds = Documents.Select(d => DemoIds.For($"knowledge:forge:{d.Key}")).ToList();
        var created = 0;
        var existing = 0;

        using (tenant.Bypass("demo knowledge and challenges"))
        {
            var workspace = await db.Workspaces.AsNoTracking().SingleOrDefaultAsync(w => w.Id == gymId, cancellationToken);
            var zone = GymTime.ResolveZone(workspace?.TimeZone);
            if (!zone.IsSuccess || !await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == adminId, cancellationToken))
            {
                logger.LogWarning("Demo knowledge and challenges skipped: the demo gym needs its time zone and its admin.");
                return new DemoSeedResult(0, 0);
            }

            var storedDocuments = (await db.KnowledgeDocuments.Where(d => documentIds.Contains(d.Id)).Select(d => d.Id)
                .ToListAsync(cancellationToken)).ToHashSet();
            for (var i = 0; i < Documents.Length; i++)
            {
                if (storedDocuments.Contains(documentIds[i]))
                {
                    existing++;
                    continue;
                }

                var d = Documents[i];
                db.KnowledgeDocuments.Add(new KnowledgeDocument
                {
                    Id = documentIds[i], WorkspaceId = gymId, Title = d.Title, Language = d.Language, SourceType = d.Source,
                    Content = d.Content, Status = KnowledgeStatus.Draft, CreatedByUserId = adminId, CreatedBy = Author,
                });
                created++;
            }

            var memberIds = Challenges.SelectMany(c => c.Members).Select(m => m.Member).Distinct()
                .ToDictionary(n => n, n => DemoIds.For($"user:{DemoIds.MemberEmail(gym, n)}"));
            var active = (await db.WorkspaceMemberships
                    .Where(m => m.WorkspaceId == gymId && m.Status == MembershipStatus.Active && memberIds.Values.Contains(m.UserId))
                    .Select(m => m.UserId).ToListAsync(cancellationToken))
                .ToHashSet();
            var podium = PointsCatalog.Badges.Single(b => b.Code == "Podium").Id;
            var today = GymTime.Today(now, zone.Value!);
            DateTimeOffset Midnight(int day) => GymTime.ToUtcLenient(today.AddDays(day), TimeOnly.MinValue, zone.Value!);

            foreach (var c in Challenges)
            {
                var challengeId = DemoIds.For($"challenge:forge:{c.Key}");
                // Rewards and participants are written only with their challenge: what staff or members changed later stays.
                if (await db.Challenges.AnyAsync(x => x.Id == challengeId, cancellationToken))
                {
                    existing++;
                    continue;
                }

                var ended = c.Status == ChallengeStatus.Ended;
                db.Challenges.Add(new Challenge
                {
                    Id = challengeId, WorkspaceId = gymId, Title = c.Title, Description = c.Description,
                    StartsAt = Midnight(c.StartDay), EndsAt = Midnight(c.EndDay), Status = c.Status,
                    CreatedByUserId = adminId, CreatedBy = Author,
                });
                created++;

                foreach (var (rank, points) in new[] { (1, 250), (2, 150), (3, 100) })
                {
                    db.ChallengeRewards.Add(new ChallengeReward
                    {
                        Id = DemoIds.For($"challengereward:forge:{c.Key}:{rank}"), WorkspaceId = gymId, ChallengeId = challengeId,
                        Rank = rank, BonusPoints = points, BadgeId = podium, CreatedBy = Author,
                    });
                    created++;
                }

                foreach (var (p, index) in c.Members.Where(m => active.Contains(memberIds[m.Member])).Select((m, i) => (m, i)))
                {
                    db.ChallengeParticipants.Add(new ChallengeParticipant
                    {
                        Id = DemoIds.For($"challengeparticipant:forge:{c.Key}:{p.Member}"), WorkspaceId = gymId,
                        ChallengeId = challengeId, UserId = memberIds[p.Member], Score = p.Score,
                        JoinedAt = Midnight(c.StartDay).AddHours(8), FinalRank = ended ? index + 1 : null, CreatedBy = Author,
                    });
                    created++;
                }
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        if (indexer is not null)
            await IndexAsync(db, tenant, indexer, gymId, documentIds, logger, cancellationToken);

        logger.LogInformation("Demo knowledge and challenges: {Created} rows added.", created);
        return new DemoSeedResult(created, existing);
    }

    /// <summary>Indexes the demo documents that are not indexed yet, so a later start with a key catches up.</summary>
    private static async Task IndexAsync(
        CoreDbContext db, ITenantScope tenant, IKnowledgeIndexer indexer, Guid gymId, List<Guid> documentIds, ILogger logger,
        CancellationToken cancellationToken)
    {
        tenant.UseWorkspace(gymId);
        var waiting = await db.KnowledgeDocuments.AsNoTracking()
            .Where(d => documentIds.Contains(d.Id) && d.Status != KnowledgeStatus.Indexed)
            .Select(d => d.Id).ToListAsync(cancellationToken);
        foreach (var id in waiting)
        {
            var result = await indexer.IndexAsync(id, cancellationToken);
            if (result.IsFailure)
            {
                // Most likely the provider or the key: do not repeat the failing call for every document.
                logger.LogWarning("Demo knowledge indexing stopped: {Error}", result.Error.Code);
                return;
            }
        }
    }
}
