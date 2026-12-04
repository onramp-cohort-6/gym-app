using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class RefreshToken : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string TokenHash { get; set; } = null!;

    /// <summary>
    /// Stable across rotation — a login mints a new SessionId, refresh carries it forward
    /// onto the replacement row. Distinct from <c>Id</c>, which changes every rotation.
    /// Used to identify "this device/session" for listing and revocation.
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// The workspace this session is currently scoped to — carried forward on every rotation
    /// like <see cref="SessionId"/>. Deliberately nullable (ON DELETE SET NULL): deleting a
    /// workspace must not delete or break the sessions pointing at it — a null falls back to
    /// the login rule on the next refresh.
    /// </summary>
    public Guid? CurrentWorkspaceId { get; set; }
    public Workspace? CurrentWorkspace { get; set; }

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>
    /// Why the row was revoked (Plan.md decision #5). Null on rows revoked before the column existed; the refresh
    /// handler reads a null as <see cref="RefreshTokenRevokedReason.RotatedOut"/>, the old behaviour.
    /// </summary>
    public RefreshTokenRevokedReason? RevokedReason { get; set; }

    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
}
