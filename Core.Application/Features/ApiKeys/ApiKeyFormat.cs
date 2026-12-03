using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Core.Application.Features.ApiKeys;

/// <summary>
/// The shape of an API key: <c>wsk_</c> + 8 hex characters (the public id, kept as the display prefix) + <c>_</c> +
/// 43 base64url characters (32 random bytes — the secret). Only the SHA-256 of the whole string is stored.
/// A presented value that does not match the shape is refused before any database work.
/// </summary>
public static partial class ApiKeyFormat
{
    public const string Marker = "wsk_";

    [GeneratedRegex("^wsk_[0-9a-f]{8}_[A-Za-z0-9_-]{43}$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();

    /// <summary>A fresh key and its public prefix (<c>wsk_xxxxxxxx</c>).</summary>
    public static (string Key, string Prefix) Generate()
    {
        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var prefix = Marker + id;
        return (prefix + "_" + secret, prefix);
    }

    public static bool IsWellFormed(string? value) => value is { Length: 56 } && KeyPattern().IsMatch(value);

    /// <summary>The public prefix of a well-formed key, else null. Safe to log; never contains the secret.</summary>
    public static string? PrefixOf(string? value) => IsWellFormed(value) ? value![..12] : null;
}
