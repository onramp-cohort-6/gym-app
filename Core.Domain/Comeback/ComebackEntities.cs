using Core.Domain.Common;

namespace Core.Domain.Comeback;

/// <summary>State of a case (ER v4.2, same names as the API contract).</summary>
public enum ComebackCaseStatus
{
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Sent = 4,
    Tracking = 5,
    Returned = 6,
    NotReturned = 7,
}

/// <summary>Set at approval: Treatment gets the message, Holdout does not.</summary>
public enum ComebackStudyGroup
{
    Treatment = 1,
    Holdout = 2,
}

/// <summary>Which members the daily scan looks for, and the message staff approve for them.</summary>
public sealed class ComebackRule : AuditableEntity, IGymScoped
{
    public const int NameMaxLength = 100;
    public const int MessageMaxLength = 1000;

    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = null!;

    /// <summary>Gym-local days since the last accepted check-in.</summary>
    public int InactiveDays { get; set; } = 14;

    /// <summary>Streak weeks the member had before they stopped.</summary>
    public int MinStreakWeeks { get; set; } = 2;

    /// <summary>How far back from the last check-in the streak is looked for.</summary>
    public int LookbackDays { get; set; } = 56;

    /// <summary>Days after a case before the same member can get another.</summary>
    public int CooldownDays { get; set; } = 30;

    public string MessageTemplate { get; set; } = null!;
    public int HoldoutPercent { get; set; } = 20;
    public bool IsEnabled { get; set; } = true;
}

/// <summary>One member found by a rule. At most one open case per member and gym.</summary>
public sealed class ComebackCase : AuditableEntity, IGymScoped
{
    /// <summary>A case in one of these is still in progress, so the member gets no second one.</summary>
    public static readonly ComebackCaseStatus[] Open =
        [ComebackCaseStatus.PendingApproval, ComebackCaseStatus.Approved, ComebackCaseStatus.Sent, ComebackCaseStatus.Tracking];

    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public Guid RuleId { get; set; }
    public DateTimeOffset DetectedAt { get; set; }

    /// <summary>Gym-local date of the last accepted check-in when the case was made.</summary>
    public DateOnly LastCheckInDate { get; set; }

    public ComebackStudyGroup? StudyGroup { get; set; }
    public ComebackCaseStatus Status { get; set; } = ComebackCaseStatus.PendingApproval;
    public Guid? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public Guid? NotificationId { get; set; }
    public DateTimeOffset? TrackingEndsAt { get; set; }

    /// <summary>The first accepted check-in after detection.</summary>
    public Guid? ReturnCheckInId { get; set; }
}
