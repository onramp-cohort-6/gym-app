using Core.Domain.Common;

namespace Core.Domain.Challenges;

/// <summary>Life cycle of a challenge (ER: <c>Challenges.Status</c>).</summary>
public enum ChallengeStatus
{
    Draft = 1,
    Active = 2,
    Ended = 3,
}

/// <summary>What a challenge counts (ER: <c>Challenges.Metric</c>). Only check-ins in V1.</summary>
public enum ChallengeMetric
{
    CheckIns = 1,
}

/// <summary>A time-boxed competition of one gym.</summary>
public sealed class Challenge : AuditableEntity, IGymScoped
{
    public const int TitleMaxLength = 150;

    public Guid WorkspaceId { get; set; }
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
    public ChallengeMetric Metric { get; set; } = ChallengeMetric.CheckIns;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public ChallengeStatus Status { get; set; } = ChallengeStatus.Draft;

    /// <summary>The staff member who created it.</summary>
    public Guid CreatedByUserId { get; set; }

    /// <summary>The cover image (a media asset of the same gym).</summary>
    public Guid? MediaAssetId { get; set; }
}

/// <summary>What one final rank (1 to 3) wins.</summary>
public sealed class ChallengeReward : AuditableEntity, IGymScoped
{
    public const int MaxRank = 3;

    /// <summary>A top-3 bonus is always higher than this.</summary>
    public const int BonusPointsMustExceed = 30;

    public Guid WorkspaceId { get; set; }
    public Guid ChallengeId { get; set; }
    public int Rank { get; set; }
    public int BonusPoints { get; set; }

    /// <summary>The badge awarded with the bonus (Podium).</summary>
    public Guid? BadgeId { get; set; }
}

/// <summary>A member who joined a challenge.</summary>
public sealed class ChallengeParticipant : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid ChallengeId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset JoinedAt { get; set; }

    /// <summary>Stored count, updated by a job.</summary>
    public int Score { get; set; }

    /// <summary>Null until the challenge has ended.</summary>
    public int? FinalRank { get; set; }

    /// <summary>The ledger row that paid the bonus. Set when it is paid.</summary>
    public Guid? RewardTransactionId { get; set; }
}
