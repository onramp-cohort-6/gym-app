using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>Where a self-service MFA reset request stands (Plan.md Phase 8, lost-device path 2).</summary>
public enum MfaResetRequestStatus
{
    /// <summary>Waiting for <see cref="MfaResetRequest.CompletesAt"/>; the owner can still cancel.</summary>
    Pending = 1,

    /// <summary>The completion job claimed it and is applying the reset; it can no longer be cancelled.</summary>
    Processing = 2,

    /// <summary>Every MFA method and recovery code was cleared and every session revoked.</summary>
    Completed = 3,

    /// <summary>Cancelled by the owner (cancel link) or dropped because the account stopped being eligible.</summary>
    Cancelled = 4
}

/// <summary>
/// A delayed, self-service MFA reset: a user who lost every second factor asks for it from the sign-in challenge screen,
/// is told by email straight away (with a cancel link) and the reset only takes effect after a delay
/// (<c>MfaReset:DelayHours</c>, 24 to 72). At most one open (Pending or Processing) request per user. The cancel token is stored
/// only as a SHA-256 hash.
/// </summary>
public sealed class MfaResetRequest : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>SHA-256 of the random cancel token that was emailed to the owner.</summary>
    public string CancelTokenHash { get; set; } = null!;

    public MfaResetRequestStatus Status { get; set; } = MfaResetRequestStatus.Pending;

    /// <summary>When the reset may be applied; before this moment only a cancel can happen.</summary>
    public DateTimeOffset CompletesAt { get; set; }

    /// <summary>Claim lease of the completion job (Processing): another worker may take over only after it expires.</summary>
    public DateTimeOffset? LockedUntil { get; set; }

    /// <summary>When the request was completed or cancelled.</summary>
    public DateTimeOffset? ResolvedAt { get; set; }

    /// <summary>Short machine reason for the outcome: <c>completed</c>, <c>cancelled-by-owner</c>, <c>email-failed</c>,
    /// <c>not-eligible</c>.</summary>
    public string? ResolvedReason { get; set; }

    public bool IsOpen => Status is MfaResetRequestStatus.Pending or MfaResetRequestStatus.Processing;
}
