using System.Security.Cryptography;

namespace Core.Application.Common.Webhooks;

/// <summary>Generation and display form of a webhook signing secret.</summary>
public static class WebhookSecret
{
    public const string Prefix = "whsec_";

    /// <summary>A new secret: <c>whsec_</c> plus 32 random bytes, base64url-encoded (256 bits of entropy).</summary>
    public static string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var text = Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return Prefix + text;
    }

    /// <summary>The only fragment of a secret that is stored in clear text: a few leading and trailing characters.</summary>
    public static string Hint(string secret) =>
        secret.Length <= Prefix.Length + 8 ? Prefix + "…" : $"{secret[..(Prefix.Length + 2)]}…{secret[^4..]}";
}
