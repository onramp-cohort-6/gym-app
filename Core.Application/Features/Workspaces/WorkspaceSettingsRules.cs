using System.Text.RegularExpressions;

namespace Core.Application.Features.Workspaces;

/// <summary>
/// The one definition of what a workspace's branding values may look like (Plan.md Phase 11):
/// display name trimmed and at most 200 characters, time zone a real IANA id, currency a
/// three-letter ISO 4217 code. A blank value means "not set" and is stored as null.
/// </summary>
public static partial class WorkspaceSettingsRules
{
    public const int DisplayNameMaxLength = 200;
    public const int TimeZoneMaxLength = 100;

    [GeneratedRegex("^[A-Za-z]{3}$")]
    private static partial Regex CurrencyShape();

    /// <summary>Trims; blank becomes null.</summary>
    public static string? NormalizeText(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    /// <summary>Upper-cases a currency code; blank becomes null. Shape is checked by <see cref="IsValidCurrency"/>.</summary>
    public static string? NormalizeCurrency(string? value) => NormalizeText(value)?.ToUpperInvariant();

    /// <summary>True when the value is null (not set) or an id the runtime knows (for example <c>Asia/Beirut</c>, <c>UTC</c>).</summary>
    public static bool IsValidTimeZone(string? value)
    {
        var normalized = NormalizeText(value);
        if (normalized is null)
            return true;
        return normalized.Length <= TimeZoneMaxLength && TimeZoneInfo.TryFindSystemTimeZoneById(normalized, out _);
    }

    /// <summary>True when the value is null (not set) or exactly three letters.</summary>
    public static bool IsValidCurrency(string? value)
    {
        var normalized = NormalizeText(value);
        return normalized is null || CurrencyShape().IsMatch(normalized);
    }
}
