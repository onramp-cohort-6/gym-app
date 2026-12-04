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

    /// <summary>
    /// The E.164 form (<c>+9613123456</c>) of the number while it is confirmed, otherwise null. Set when the number is confirmed
    /// and cleared whenever the confirmation is cleared. A partial unique index over the confirmed values makes a confirmed number
    /// belong to exactly one account, which is what lets it be a sign-in identifier (Phase 6).
    /// </summary>
    public string? NormalizedNumber { get; set; }
}
