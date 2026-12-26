using Core.Domain.Common;

namespace Core.Domain.Points;

/// <summary>Why a ledger row exists (ER: <c>PointTransactions.Reason</c>).</summary>
public enum PointReason
{
    /// <summary>Earned through a <see cref="PointRule"/>.</summary>
    Rule = 1,
    ShopSpend = 2,
    ShopRefund = 3,

    /// <summary>A manual adjustment by staff.</summary>
    StaffAward = 4,
    ChallengeBonus = 5,
}

/// <summary>Period a leaderboard snapshot covers. Only months are closed in V1.</summary>
public enum LeaderboardPeriod
{
    Month = 1,
}

/// <summary>The codes of the per-gym point rules (ER v4.2). A gym changes the points and the switch, never the code.</summary>
public static class PointRuleCodes
{
    public const string CheckIn = "CheckIn";
    public const string Streak3 = "Streak3";
    public const string Streak4 = "Streak4";
    public const string Streak5 = "Streak5";
    public const string Visit6 = "Visit6";
    public const string Visit7 = "Visit7";
    public const string Comeback14 = "Comeback14";
    public const string ChallengeTop3 = "ChallengeTop3";
    public const string BuddyDay = "BuddyDay";
    public const string Referral = "Referral";
}

/// <summary>What one gym pays for an event, and whether the rule is on.</summary>
public sealed class PointRule : AuditableEntity, IGymScoped
{
    public const int CodeMaxLength = 50;

    public Guid WorkspaceId { get; set; }

    /// <summary>One of <see cref="PointRuleCodes"/>. Unique within the gym.</summary>
    public string Code { get; set; } = null!;

    public int Points { get; set; }
    public bool IsEnabled { get; set; } = true;
}

/// <summary>A period in which earned points are multiplied (for example a double-points weekend).</summary>
public sealed class DoublePointsWindow : AuditableEntity, IGymScoped
{
    public const int NameMaxLength = 100;
    public const int DefaultMultiplier = 2;

    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = null!;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int Multiplier { get; set; } = DefaultMultiplier;
}

/// <summary>
/// One row of the points ledger. The balance of a member is the sum of their rows, never edited by hand.
/// Plus earns, minus spends.
/// </summary>
public sealed class PointTransaction : AuditableEntity, IGymScoped
{
    public const int NoteMaxLength = 200;
    public const int IdempotencyKeyMaxLength = 200;
    public const int SourceTypeMaxLength = 50;

    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }

    /// <summary>What was given: after the daily cap and any multiplier.</summary>
    public int Points { get; set; }

    /// <summary>The amount before the daily cap cut it. Null when the cap did not cut it.</summary>
    public int? OriginalPoints { get; set; }

    /// <summary>The multiplier applied inside a double-points window (2). Null otherwise.</summary>
    public decimal? Multiplier { get; set; }

    public PointReason Reason { get; set; }

    /// <summary>Text typed by staff for adjustments and check-in corrections.</summary>
    public string? Note { get; set; }

    public Guid? RuleId { get; set; }

    /// <summary>Kind of the thing that caused the row (polymorphic, no foreign key).</summary>
    public string? SourceType { get; set; }

    /// <summary>Id of the thing that caused the row (polymorphic, no foreign key).</summary>
    public Guid? SourceId { get; set; }

    /// <summary>Staff member who made a manual award or adjustment.</summary>
    public Guid? AwardedByUserId { get; set; }

    /// <summary>Unique across the ledger: a retried job or request cannot pay twice.</summary>
    public string IdempotencyKey { get; set; } = null!;

    public DateTimeOffset OccurredAt { get; set; }
}

/// <summary>
/// The stored summary of a member's points in one gym (composite key: gym and member). Kept in step with the
/// ledger by the write path, in the same transaction as the ledger row.
/// </summary>
public sealed class MemberPoints : IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }

    /// <summary>Points that can be spent. Never below 0.</summary>
    public int Balance { get; set; }

    /// <summary>All points ever earned; decides the level. Spending does not lower it.</summary>
    public int LifetimePoints { get; set; }

    public int LevelNumber { get; set; } = 1;

    /// <summary>Consecutive weeks with 3 or more visits.</summary>
    public int StreakWeeks { get; set; }

    public int BestStreakWeeks { get; set; }

    /// <summary>Gym-local Monday of the last week already counted into the streak.</summary>
    public DateOnly? StreakWeekStart { get; set; }

    /// <summary>Points earned on <see cref="EarnedTodayDate"/>, for the daily cap.</summary>
    public int EarnedToday { get; set; }

    /// <summary>The gym-local date <see cref="EarnedToday"/> belongs to.</summary>
    public DateOnly? EarnedTodayDate { get; set; }

    public DateOnly? LastCheckInDate { get; set; }
}

/// <summary>A badge a member has earned in one gym. Badges themselves are global.</summary>
public sealed class UserBadge : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public Guid BadgeId { get; set; }
    public DateTimeOffset AwardedAt { get; set; }
}

/// <summary>A closed leaderboard period of one gym, with its ranked entries.</summary>
public sealed class LeaderboardSnapshot : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public LeaderboardPeriod Period { get; set; } = LeaderboardPeriod.Month;

    /// <summary>First gym-local day of the period.</summary>
    public DateOnly PeriodStart { get; set; }

    /// <summary>Last gym-local day of the period.</summary>
    public DateOnly PeriodEnd { get; set; }

    public DateTimeOffset ClosedAt { get; set; }

    public List<LeaderboardEntry> Entries { get; set; } = [];
}

/// <summary>One member's place in a closed leaderboard. Ties share a rank.</summary>
public sealed class LeaderboardEntry : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid SnapshotId { get; set; }
    public Guid UserId { get; set; }
    public int Rank { get; set; }
    public int Points { get; set; }
}
