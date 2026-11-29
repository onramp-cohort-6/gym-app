using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// A single-use 2FA recovery code. Hashed at rest the same way as refresh tokens
/// (high-entropy random secret — no need to ever decrypt it back).
/// </summary>
public sealed class RecoveryCode : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string CodeHash { get; set; } = null!;

    public DateTimeOffset? UsedAt { get; set; }
    public bool IsUsed => UsedAt.HasValue;
}
