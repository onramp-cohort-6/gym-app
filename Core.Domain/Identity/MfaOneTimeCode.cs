using Core.Domain.Common;

namespace Core.Domain.Identity;

/// <summary>
/// A single-use 6-digit code issued for one MFA challenge on a dispatch-based channel
/// (Email/SMS/WhatsApp/Push). Deliberately separate from <see cref="RecoveryCode"/>: this is
/// short-lived and tied to one login challenge, a recovery code is a long-lived backup credential.
/// TOTP never has a row here — its code is computed locally, never dispatched or stored.
/// </summary>
public sealed class MfaOneTimeCode : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public MfaChannel Channel { get; set; }
    public string CodeHash { get; set; } = null!;

    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }

    public bool IsUsed => UsedAt.HasValue;
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
}
