using System.Text.RegularExpressions;

namespace Core.Domain.Identity;

/// <summary>
/// Allowed email domains of a Managed organisation (S6). Exact match only, case-insensitive:
/// no wildcard, no sub-domain matching ("a.example.com" does not match "example.com").
/// </summary>
public static partial class EmailDomainRules
{
    [GeneratedRegex(@"^(?=.{4,253}$)([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,63}$")]
    private static partial Regex DomainPattern();

    /// <summary>Lower-cased, trimmed domain, or null when it is not a plain domain name (no "@", no wildcard, no path).</summary>
    public static string? Normalize(string? domain)
    {
        var d = (domain ?? string.Empty).Trim().ToLowerInvariant();
        return DomainPattern().IsMatch(d) ? d : null;
    }

    /// <summary>The domain part of an email, lower-cased; null when there is none.</summary>
    public static string? DomainOf(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;
        var at = email.LastIndexOf('@');
        return at > 0 && at < email.Length - 1 ? email[(at + 1)..].Trim().ToLowerInvariant() : null;
    }

    /// <summary>True when there is no restriction, or the email's domain is one of the allowed domains exactly.</summary>
    public static bool Allows(IReadOnlyCollection<string> allowedDomains, string email) =>
        allowedDomains.Count == 0 || (DomainOf(email) is { } d && allowedDomains.Contains(d, StringComparer.OrdinalIgnoreCase));

    /// <summary>"name" + the single allowed domain; null unless exactly one domain is configured.</summary>
    public static string? Build(string name, IReadOnlyCollection<string> allowedDomains) =>
        allowedDomains.Count == 1 && !string.IsNullOrWhiteSpace(name) && !name.Contains('@')
            ? $"{name.Trim().ToLowerInvariant()}@{allowedDomains.Single().ToLowerInvariant()}"
            : null;
}
