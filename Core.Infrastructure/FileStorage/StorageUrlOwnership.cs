using System.Text.RegularExpressions;

namespace Core.Infrastructure.FileStorage;

/// <summary>
/// The one "is this URL ours" check both storage providers run before deleting anything. A stored
/// URL (<c>User.ProfilePicUrl</c>, <c>AppIntegration.Img</c>) is free text as far as the database is
/// concerned, so a provider must never act on its last path segment alone.
/// </summary>
public static partial class StorageUrlOwnership
{
    /// <summary>Matches the file names the upload handlers generate: one flat, <c>.webp</c> file name.</summary>
    [GeneratedRegex(@"^[A-Za-z0-9_\-]+\.webp$", RegexOptions.CultureInvariant)]
    public static partial Regex OwnedFileName();

    /// <summary>
    /// <c>true</c> when <paramref name="url"/> is <paramref name="baseUrl"/> (case-insensitive, trailing slash
    /// ignored) followed by exactly one file name of the form <c>[A-Za-z0-9_-]+.webp</c>.
    /// Anything else (other host, other folder, <c>..</c>, backslashes, query strings, empty) is not ours.
    /// </summary>
    public static bool TryGetOwnedFileName(string? url, string? baseUrl, out string fileName)
    {
        fileName = string.Empty;
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(baseUrl)) return false;

        var prefix = baseUrl.TrimEnd('/') + "/";
        if (!url.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;

        var remainder = url[prefix.Length..];
        if (!OwnedFileName().IsMatch(remainder)) return false;

        fileName = remainder;
        return true;
    }
}
