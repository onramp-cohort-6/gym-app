using Core.Domain.Common;

namespace Core.Domain.Identity;

public sealed class PhoneNumber : AuditableEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string? Name { get; set; }
    public string? DialCode { get; set; }
    public string Number { get; set; } = null!;

    /// <summary>
    /// True once the owner proved control of the number with an SMS code (Phase 6). Changing <see cref="DialCode"/> or
    /// <see cref="Number"/> clears it. Phone-based MFA (SMS, WhatsApp) only ever uses a confirmed number.
    /// </summary>
    public bool IsVerified { get; set; }

    public DateTimeOffset? VerifiedAt { get; set; }
}
