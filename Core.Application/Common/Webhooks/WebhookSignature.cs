using System.Security.Cryptography;
using System.Text;

namespace Core.Application.Common.Webhooks;

/// <summary>
/// The signature scheme of every webhook request. Headers: <c>X-Webhook-Timestamp</c> (Unix seconds) and
/// <c>X-Webhook-Signature: v1=&lt;hex&gt;</c>, where the hex value is HMAC-SHA256, keyed with the endpoint's
/// secret, over the ASCII text <c>"{timestamp}.{body}"</c> — the exact request body bytes. Because the timestamp
/// is inside the signed text, a receiver that rejects timestamps older than a few minutes is protected against replay.
/// </summary>
public static class WebhookSignature
{
    public const string TimestampHeader = "X-Webhook-Timestamp";
    public const string SignatureHeader = "X-Webhook-Signature";
    public const string EventHeader = "X-Webhook-Event";
    public const string DeliveryHeader = "X-Webhook-Delivery";
    public const string Version = "v1";

    /// <summary>The value of the <c>X-Webhook-Signature</c> header: <c>v1=&lt;lowercase hex&gt;</c>.</summary>
    public static string Sign(string secret, long unixSeconds, ReadOnlySpan<byte> body)
    {
        var prefix = Encoding.ASCII.GetBytes($"{unixSeconds}.");
        var message = new byte[prefix.Length + body.Length];
        prefix.CopyTo(message, 0);
        body.CopyTo(message.AsSpan(prefix.Length));
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), message);
        return $"{Version}={Convert.ToHexStringLower(mac)}";
    }

    /// <summary>
    /// Receiver-side check (documented sample and used by the tests): constant-time comparison, and the
    /// timestamp must be within <paramref name="tolerance"/> of <paramref name="now"/>.
    /// </summary>
    public static bool Verify(string secret, string timestampHeader, string signatureHeader, ReadOnlySpan<byte> body,
        TimeSpan tolerance, DateTimeOffset now)
    {
        if (!long.TryParse(timestampHeader, out var timestamp)) return false;
        if ((now - DateTimeOffset.FromUnixTimeSeconds(timestamp)).Duration() > tolerance) return false;
        var expected = Encoding.ASCII.GetBytes(Sign(secret, timestamp, body));
        var actual = Encoding.ASCII.GetBytes(signatureHeader);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
