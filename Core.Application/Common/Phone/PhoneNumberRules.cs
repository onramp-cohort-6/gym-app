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
        phone.NormalizedNumber = null;
    }

    /// <summary>
    /// How a sign-in identifier is read as a phone number. Only the international form counts: a leading <c>+</c> (never part of
    /// an email or username) or <c>00</c>. A bare national number is never guessed into a country. Returns the E.164 value to
    /// look up, or false when the identifier is not a phone number.
    /// </summary>
    public static bool TryParseLoginIdentifier(string? identifier, out string e164)
    {
        e164 = string.Empty;
        if (string.IsNullOrWhiteSpace(identifier)) return false;
        var trimmed = identifier.Trim();
        if (trimmed.Length > 40) return false;
        if (!trimmed.StartsWith('+') && !trimmed.StartsWith("00", StringComparison.Ordinal)) return false;
        return WhatsAppAddress.TryNormalize(null, trimmed, out e164);
    }

    /// <summary>True when the identifier starts with a plus sign: it cannot be a username, so only the phone lookup applies.</summary>
    public static bool IsPlusForm(string? identifier) => identifier is not null && identifier.TrimStart().StartsWith('+');
}
