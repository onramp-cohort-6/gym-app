namespace Core.Domain.Identity;

/// <summary>
/// The single home of the platform username rules: format, length, reserved names,
/// normalization and suggestion candidates. Format applies on write only — values already
/// stored are never re-validated. Usernames are unique case-insensitively across the
/// installation (see <see cref="User.UsernameNormalized"/>).
/// </summary>
public static class UsernameRules
{
    public const int MinLength = 3;
    public const int MaxLength = 50;
    public const int MaxSuggestions = 3;

    public const string InvalidCode = "Username.Invalid";
    public const string ReservedCode = "Username.Reserved";
    public const string TakenCode = "Username.Taken";

    public const string InvalidMessage =
        "Username must be 3 to 50 characters: letters, digits, dot, underscore or hyphen only.";
    public const string ReservedMessage = "This username is reserved.";

    public static readonly IReadOnlySet<string> Reserved = new HashSet<string>(StringComparer.Ordinal)
    {
        "admin", "administrator", "root", "system", "support", "superadmin", "owner", "platform",
        "staff", "moderator", "security", "noreply", "postmaster", "webmaster", "api", "null", "undefined"
    };

    private static readonly string[] SuggestionSuffixes = ["2", "7", "3", "9", "12", "21", "42", "77", "99", "123"];

    /// <summary>The comparison form: trimmed and lower-cased.</summary>
    public static string Normalize(string username) => username.Trim().ToLowerInvariant();

    /// <summary>The stored (display) form: exactly as typed, minus surrounding whitespace.</summary>
    public static string Display(string username) => username.Trim();

    public static bool IsReserved(string username) => Reserved.Contains(Normalize(username));

    /// <summary>
    /// Returns <see cref="InvalidCode"/> (format/length), <see cref="ReservedCode"/> (reserved
    /// name and the caller is not a platform admin) or null when the name is acceptable.
    /// </summary>
    public static string? Validate(string username, bool callerIsPlatformAdmin)
    {
        var name = Display(username);
        if (name.Length is < MinLength or > MaxLength) return InvalidCode;
        foreach (var c in name)
        {
            var ok = c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '_' or '-';
            if (!ok) return InvalidCode;
        }
        return !callerIsPlatformAdmin && IsReserved(name) ? ReservedCode : null;
    }

    public static string MessageFor(string code) => code == ReservedCode ? ReservedMessage : InvalidMessage;

    /// <summary>
    /// Deterministic alternatives for a requested (valid) name: the name plus a short digit
    /// suffix, trimmed to the length limit. Always valid and never reserved; the caller checks
    /// which ones are free.
    /// </summary>
    public static IReadOnlyList<string> SuggestionCandidates(string requested)
    {
        var name = Display(requested);
        var result = new List<string>();
        foreach (var suffix in SuggestionSuffixes)
        {
            var baseName = name.Length + suffix.Length > MaxLength ? name[..(MaxLength - suffix.Length)] : name;
            var candidate = baseName + suffix;
            if (Validate(candidate, false) is null) result.Add(candidate);
        }
        return result;
    }

    public static string TakenMessage(IReadOnlyList<string> suggestions) =>
        suggestions.Count == 0
            ? "This username is taken."
            : $"This username is taken. Try: {string.Join(", ", suggestions)}.";
}
