using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Points.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M4 points, levels, badges and leaderboards. The sample caller is Layla (Iron Regular, 6,420 lifetime and 1,940 to spend, as on screens 21 and 22).
/// Transactions are <c>6a1d0004-0002-…</c>, double-points windows <c>6a1d0004-0003-…</c>.
/// </summary>
public static class PointsSamples
{
    /// <summary>The handbook levels (M4, Seed A), by minimum lifetime points.</summary>
    public static readonly IReadOnlyList<LevelDto> Levels =
    [
        new(1, "Rookie", 0), new(2, "Starter", 500), new(3, "Committed", 2000), new(4, "Iron Regular", 4500),
        new(5, "Gym Veteran", 7500), new(6, "Club Captain", 12000),
    ];

    public static LevelDto LevelFor(int lifetime) => Levels.Last(l => l.MinLifetimePoints <= lifetime);

    public static LevelDto? NextLevelFor(int lifetime) => Levels.FirstOrDefault(l => l.MinLifetimePoints > lifetime);

    /// <summary>Weekly visit bonuses: Streak3 to Streak5 and Visit6, Visit7 (the mixed naming is intended).</summary>
    public static readonly IReadOnlyList<WeekBonusDto> WeekBonuses = [new(3, 25), new(4, 40), new(5, 75), new(6, 100), new(7, 125)];

    public static readonly IReadOnlyList<PointRuleDto> Rules =
    [
        new("CheckIn", 10, true), new("Streak3", 25, true), new("Streak4", 40, true), new("Streak5", 75, true),
        new("Visit6", 100, true), new("Visit7", 125, true), new("Comeback14", 50, true), new("ChallengeTop3", 100, true),
        new("BuddyDay", 15, false),
    ];

    public static readonly IReadOnlyList<DoublePointsWindowDto> Windows =
    [
        new(Guid.Parse("6a1d0004-0003-4000-8000-000000000001"), "Holiday double points",
            new DateTimeOffset(2026, 12, 20, 22, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 27, 22, 0, 0, TimeSpan.Zero), 2),
        new(Guid.Parse("6a1d0004-0003-4000-8000-000000000002"), "Back-to-gym week",
            new DateTimeOffset(2027, 1, 3, 22, 0, 0, TimeSpan.Zero), new DateTimeOffset(2027, 1, 10, 22, 0, 0, TimeSpan.Zero), 2),
    ];

    public const int LaylaBalance = 1940;
    public const int LaylaLifetime = 6420;

    public static readonly PointsSummaryDto LaylaSummary = new(LaylaBalance, LaylaLifetime, LevelFor(LaylaLifetime),
        NextLevelFor(LaylaLifetime), NextLevelFor(LaylaLifetime)?.MinLifetimePoints - LaylaLifetime, 4, 9, 2, 3, [new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 15)], WeekBonuses, null);

    private static PointTransactionDto Tx(
        int n, int daysAgo, int points, PointReason reason, string title, string? detail = null, int? originalPoints = null, decimal? multiplier = null) =>
        new(Guid.Parse($"6a1d0004-0002-4000-8000-{n:D12}"), Now.AddDays(-daysAgo).AddHours(-n), points, reason, title, detail, originalPoints, multiplier);

    /// <summary>Layla's points history, newest first. One check-in fell in a double-points window; one challenge bonus was cut by the daily cap.</summary>
    public static readonly IReadOnlyList<PointTransactionDto> LaylaTransactions =
    [
        Tx(1, 2, 10, PointReason.Rule, "Check-in", "Tuesday 15 December"),
        Tx(2, 3, 20, PointReason.Rule, "Check-in", "Monday 14 December", multiplier: 2),
        Tx(3, 5, -150, PointReason.ShopSpend, "Protein shake x2", "Reservation R-0041"),
        Tx(4, 6, 40, PointReason.Rule, "4th visit this week", null),
        Tx(5, 7, 25, PointReason.Rule, "3rd visit this week", null),
        Tx(6, 16, 100, PointReason.ChallengeBonus, "November check-in challenge", "3rd place", originalPoints: 150),
        Tx(7, 19, 50, PointReason.StaffAward, "Thank you from the front desk", "Helped set up the spin room"),
        Tx(8, 22, 75, PointReason.ShopRefund, "Reservation R-0037 cancelled", "Points returned"),
    ];

    private sealed record Standing(SampleMember Member, int Month, int Lifetime);

    private static readonly Standing[] Standings =
    [
        new(Omar, 420, 9800), new(Layla, 385, LaylaLifetime), new(Sara, 310, 3100), new(Nour, 260, 1250), new(Karim, 190, 640), new(Rami, 120, 150),
    ];

    public static LeaderboardDto Leaderboard(LeaderboardPeriod period)
    {
        var rows = Standings.OrderByDescending(s => period == LeaderboardPeriod.Month ? s.Month : s.Lifetime).ToList();
        var entries = rows.Select((s, i) => new LeaderboardEntryDto(i + 1, s.Member.UserId, s.Member.DisplayName, s.Member.AvatarUrl,
            LevelFor(s.Lifetime).Name, period == LeaderboardPeriod.Month ? s.Month : s.Lifetime)).Take(10).ToList();
        var me = entries.First(e => e.UserId == Layla.UserId);
        return period == LeaderboardPeriod.Month
            ? new LeaderboardDto(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), entries, new LeaderboardMeDto(me.Rank, me.Points, false))
            : new LeaderboardDto(null, null, entries, new LeaderboardMeDto(me.Rank, me.Points, false));
    }

    /// <summary>A member's balance and level for the staff view; unknown ids fall back to Layla.</summary>
    public static (int Balance, int Lifetime) Totals(Guid userId)
    {
        var s = Standings.FirstOrDefault(x => x.Member.UserId == userId);
        return s is null || s.Member == Layla ? (LaylaBalance, LaylaLifetime) : (s.Lifetime - 210, s.Lifetime);
    }

    private static BadgeDto Badge(string code, string name, string description, int target, int current, int? earnedDaysAgo) =>
        new(code, name, description, $"badge-{code.ToLowerInvariant()}", earnedDaysAgo is not null,
            earnedDaysAgo is null ? null : Now.AddDays(-earnedDaysAgo.Value), current, target);

    /// <summary>Layla's progress on the 8 badges.</summary>
    public static readonly IReadOnlyList<BadgeDto> LaylaBadges =
    [
        Badge("FirstStep", "First step", "Check in for the first time.", 1, 1, 180),
        Badge("Regular", "Regular", "Check in 3 times in one week.", 3, 3, 150),
        Badge("IronHabit", "Iron habit", "Keep an 8-week streak.", 8, 4, null),
        Badge("Comeback", "Comeback", "Come back after 14 days away.", 1, 0, null),
        Badge("TrainingBuddy", "Training buddy", "Train with a partner for the first time.", 1, 1, 40),
        Badge("Recruiter", "Recruiter", "Invite a friend who joins the gym.", 1, 0, null),
        Badge("Challenger", "Challenger", "Finish a challenge.", 1, 1, 16),
        Badge("Podium", "Podium", "Finish a challenge in the top 3.", 1, 1, 16),
    ];

    public static IReadOnlyList<EarnedBadgeDto> Earned(IEnumerable<BadgeDto> badges) =>
        [.. badges.Where(b => b.IsEarned).Select(b => new EarnedBadgeDto(b.Code, b.Name, b.IconKey, b.AwardedAt!.Value))];

    /// <summary>Profiles other members see; partners carry their direct conversation (same ids as the M8 samples).</summary>
    public static MemberProfileDto Profile(Guid userId)
    {
        var m = Everyone.FirstOrDefault(x => x.UserId == userId) ?? Omar;
        var (_, lifetime) = Totals(m.UserId);
        Guid? conversation = m == Omar ? Guid.Parse("6a1d0008-0001-4000-8000-000000000002")
            : m == Sara ? Guid.Parse("6a1d0008-0001-4000-8000-000000000003") : null;
        return new MemberProfileDto(m.UserId, m.DisplayName, m.AvatarUrl,
            m == Omar ? "Powerlifting on weekday mornings." : "Here for the classes and the people.",
            m == Omar ? "Squat 180 kg by summer." : "Stay consistent, three visits a week.",
            m == Omar ? ExperienceLevel.Advanced : ExperienceLevel.Intermediate,
            [new PreferredTimeSlot(DayOfWeek.Monday, new TimeOnly(7, 0), new TimeOnly(8, 30)), new PreferredTimeSlot(DayOfWeek.Thursday, new TimeOnly(7, 0), new TimeOnly(8, 30))],
            true, LevelFor(lifetime), Earned(LaylaBadges.Take(3)), conversation is not null, conversation);
    }
}
