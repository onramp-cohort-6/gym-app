namespace Core.Application.Common.Validation;

/// <summary>
/// A link a user or admin supplies and the client later renders as an anchor (social links, notification links).
/// Only an absolute http(s) URL or an app-relative path is accepted, so <c>javascript:</c>, <c>data:</c> and
/// protocol-relative <c>//host</c> values can never become a clickable script or open redirect.
/// </summary>
public static class SafeLink
{
    /// <summary>
    /// For free-form handles ("fb.com/jsmith", "@jsmith"): anything without a URL scheme passes, a value that names a
    /// scheme must be http or https, so <c>javascript:</c>/<c>data:</c>/<c>vbscript:</c> are refused.
    /// </summary>
    public static bool IsNotScriptable(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;

        var v = value.Trim();
        if (v.Any(char.IsControl))
            return false;

        var colon = v.IndexOf(':');
        if (colon <= 0)
            return true;

        var scheme = v[..colon];
        var looksLikeScheme = char.IsLetter(scheme[0]) && scheme.All(c => char.IsLetterOrDigit(c) || c is '+' or '-' or '.');
        return !looksLikeScheme
            || scheme.Equals("http", StringComparison.OrdinalIgnoreCase)
            || scheme.Equals("https", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsSafe(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return true;   // emptiness is each validator's own rule

        var v = value.Trim();
        if (v.Any(char.IsControl))
            return false;

        if (v.StartsWith('/'))
            return !v.StartsWith("//") && !v.StartsWith("/\\");

        return Uri.TryCreate(v, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
