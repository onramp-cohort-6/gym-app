using Core.Application.Common.Notifications;
using Core.Domain.Identity;

namespace Core.Application.Common.Phone;

/// <summary>Rules shared by every handler that changes or uses a user's phone numbers (Phase 6).</summary>
public static class PhoneNumberRules
{
    /// <summary>The E.164 form of a stored number (<c>+15551234567</c>), or false when it cannot be made one (never guesses a country).</summary>
    public static bool TryGetE164(PhoneNumber phone, out string e164) =>
        WhatsAppAddress.TryNormalize(phone.DialCode, phone.Number, out e164);

    /// <summary>The address a phone-based MFA code is sent to: the oldest confirmed number in E.164, or null.</summary>
    public static string? GetMfaRecipient(User user)
    {
        var phone = user.GetMfaPhoneNumber();
        return phone is not null && TryGetE164(phone, out var e164) ? e164 : null;
    }

    /// <summary>
    /// Decision #12: while SMS or WhatsApp MFA is on, the number it delivers to cannot be changed or removed (a changed number
    /// would silently leave MFA pointed at a dead number). The user turns the channel off first. Returns the refusal, or null.
    /// </summary>
    public static Error? LockedByMfa(User user, PhoneNumber phone) =>
        user.HasPhoneMfaEnabled && user.GetMfaPhoneNumber()?.Id == phone.Id
            ? Error.Conflict("PhoneNumber.LockedByMfa", "This number is used for two-factor sign-in. Turn off SMS and WhatsApp two-factor first.")
            : null;

    /// <summary>A changed number is no longer confirmed: the owner must prove it again.</summary>
    public static void ClearVerification(PhoneNumber phone)
    {
        phone.IsVerified = false;
        phone.VerifiedAt = null;
    }
}
