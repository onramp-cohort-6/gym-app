using System.Text;

namespace Core.Application.Common.Notifications;

/// <summary>
/// Phone-number rules for WhatsApp. Twilio wants <c>whatsapp:+15551234567</c>: an E.164 number (a plus, a country code and at most
/// 15 digits in total) behind the channel prefix. Users type numbers in many shapes, so everything is normalised here once.
/// </summary>
public static class WhatsAppAddress
{
    public const string Prefix = "whatsapp:";
    private const int MinDigits = 8;
    private const int MaxDigits = 15;

    /// <summary>
    /// Normalises a user's number to E.164 (<c>+15551234567</c>) or returns false. Accepts spaces, dashes, dots and brackets, a
    /// <c>whatsapp:</c> prefix, <c>00</c> as an international prefix, and a separate dial code (dial code <c>+961</c> with number
    /// <c>03 123 456</c> gives <c>+9613123456</c>: the national trunk zero is dropped). A number without a plus and without a dial
    /// code is refused — guessing a country would message a stranger.
    /// </summary>
    public static bool TryNormalize(string? dialCode, string? number, out string e164)
    {
        e164 = string.Empty;
        var national = Clean(number, out var numberHasPlus);
        if (national.Length == 0) return false;

        string digits;
        if (numberHasPlus)
        {
            digits = national;
        }
        else if (national.StartsWith("00", StringComparison.Ordinal))
        {
            digits = national[2..];
        }
        else
        {
            var dial = Clean(dialCode, out _);
            if (dial.StartsWith("00", StringComparison.Ordinal)) dial = dial[2..];
            if (dial.Length == 0) return false;
            digits = dial + national.TrimStart('0');
        }

        if (digits.Length is < MinDigits or > MaxDigits || digits[0] == '0')
            return false;
        e164 = "+" + digits;
        return true;
    }

    public static bool TryNormalize(string? number, out string e164) => TryNormalize(null, number, out e164);

    /// <summary>The Twilio form (<c>whatsapp:+15551234567</c>) of a number that is valid or can be normalised; false when invalid.</summary>
    public static bool TryToTwilioAddress(string? number, out string address)
    {
        address = string.Empty;
        if (!TryNormalize(number, out var e164)) return false;
        address = Prefix + e164;
        return true;
    }

    /// <summary>Hides all but the last four digits for logs (<c>+*******4567</c>).</summary>
    public static string Mask(string? number)
    {
        if (string.IsNullOrEmpty(number)) return "(none)";
        var digits = new string(number.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length <= 4) return "****";
        return "+" + new string('*', digits.Length - 4) + digits[^4..];
    }

    private static string Clean(string? value, out bool hasPlus)
    {
        hasPlus = false;
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var trimmed = value.Trim();
        if (trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) trimmed = trimmed[Prefix.Length..].TrimStart();
        hasPlus = trimmed.StartsWith('+');
        var sb = new StringBuilder(trimmed.Length);
        foreach (var ch in trimmed)
        {
            if (char.IsAsciiDigit(ch)) sb.Append(ch);
            else if (ch is ' ' or '-' or '.' or '(' or ')' or '+' or ' ') continue;
            else return string.Empty;   // letters etc.: not a phone number
        }
        return sb.ToString();
    }
}
