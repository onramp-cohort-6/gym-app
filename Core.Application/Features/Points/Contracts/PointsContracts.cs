using System.Text.Json.Serialization;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Points.Contracts;

/// <summary>Earned or spent points, for the transactions filter.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PointDirection>))]
public enum PointDirection
{
    Earned,
    Spent,
}

/// <summary>Why points moved (ER: <c>PointTransactions.Reason</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PointReason>))]
public enum PointReason
{
    Rule,
    ShopSpend,
    ShopRefund,
    StaffAward,
    ChallengeBonus,
}

/// <summary>Leaderboard period: this gym-local month, or all time.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LeaderboardPeriod>))]
public enum LeaderboardPeriod
{
    Month,
    All,
}

/// <summary>A level (global, fixed by the platform).</summary>
public sealed record LevelDto(int Number, string Name, int MinLifetimePoints);

/// <summary>An extra bonus for reaching a number of visits this week.</summary>
public sealed record WeekBonusDto(int Visits, int Points);

/// <summary>The double-points window running now.</summary>
public sealed record ActiveDoubleWindowDto(string Name, DateTimeOffset EndsAt, int Multiplier);

/// <summary>
/// The caller's points screen. <see cref="WeekDays"/> are the gym-local dates this week with an accepted check-in;
/// <see cref="NextLevel"/> and <see cref="PointsToNextLevel"/> are null at the top level. <see cref="BestStreakWeeks"/> is the
/// longest streak so far (ER v4.2 <c>MemberPoints.BestStreakWeeks</c>).
/// </summary>
public sealed record PointsSummaryDto(
    int Balance,
    int LifetimePoints,
    LevelDto Level,
    LevelDto? NextLevel,
    int? PointsToNextLevel,
    int StreakWeeks,
    int BestStreakWeeks,
    int WeekVisits,
    int WeekTarget,
    IReadOnlyList<DateOnly> WeekDays,
    IReadOnlyList<WeekBonusDto> WeekBonuses,
    ActiveDoubleWindowDto? ActiveDoubleWindow);

/// <summary>
/// One points movement: plus earns, minus spends. <see cref="Points"/> is what was given; <see cref="OriginalPoints"/> is the
/// amount before the daily cap cut it (null when it did not); <see cref="Multiplier"/> is 2 inside a double-points window
/// (null outside one). ER v4.2 <c>PointTransactions</c>.
/// </summary>
public sealed record PointTransactionDto(
    Guid Id, DateTimeOffset OccurredAt, int Points, PointReason Reason, string Title, string? Detail, int? OriginalPoints, decimal? Multiplier);

/// <summary>One leaderboard row.</summary>
public sealed record LeaderboardEntryDto(int Rank, Guid UserId, string DisplayName, string? AvatarUrl, string LevelName, int Points);

/// <summary>The caller's own place; Rank is null when the caller hides from the leaderboard.</summary>
public sealed record LeaderboardMeDto(int? Rank, int Points, bool IsHidden);

/// <summary>The top 10 of a period and the caller's place. PeriodStart and PeriodEnd are null for all time.</summary>
public sealed record LeaderboardDto(DateOnly? PeriodStart, DateOnly? PeriodEnd, IReadOnlyList<LeaderboardEntryDto> Entries, LeaderboardMeDto Me);

/// <summary>A point rule; Code is a string so the set can grow (for example Streak4, Visit6).</summary>
public sealed record PointRuleDto(string Code, int Points, bool IsEnabled);

/// <summary>Body of <c>PUT /point-rules/{code}</c>.</summary>
public sealed record UpdatePointRuleRequest(int Points, bool IsEnabled);

/// <summary>A double-points window.</summary>
public sealed record DoublePointsWindowDto(Guid Id, string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Multiplier);

/// <summary>Body of <c>POST /double-points-windows</c> and <c>PUT /double-points-windows/{id}</c>.</summary>
public sealed record SaveDoublePointsWindowRequest(string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Multiplier);

/// <summary>A member's points as staff see them, with a cursor page of transactions.</summary>
public sealed record MemberPointsDto(int Balance, int LifetimePoints, string LevelName, CursorPage<PointTransactionDto> Transactions);

/// <summary>Body of <c>POST /gyms/mine/members/{userId}/points/adjustments</c>: plus or minus, reason up to 200 characters.</summary>
public sealed record PointsAdjustmentRequest(int Points, string Reason);

/// <summary>The adjustment transaction and the member's new balance.</summary>
public sealed record PointsAdjustmentDto(Guid TransactionId, int Balance);

/// <summary>One of the 8 badges, with the caller's progress.</summary>
public sealed record BadgeDto(
    string Code,
    string Name,
    string Description,
    string IconKey,
    bool IsEarned,
    DateTimeOffset? AwardedAt,
    int ProgressCurrent,
    int ProgressTarget);

/// <summary>Every badge and how many the caller has earned.</summary>
public sealed record BadgesDto(int EarnedCount, IReadOnlyList<BadgeDto> Items);

/// <summary>An earned badge, as a check-in result or a member profile shows it.</summary>
public sealed record EarnedBadgeDto(string Code, string Name, string IconKey, DateTimeOffset AwardedAt);
