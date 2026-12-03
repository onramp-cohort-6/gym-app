using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Webhooks;
using Core.Infrastructure.Webhooks;
using Core.Test.Infrastructure;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 14 — the security building blocks of outbound webhooks that need no database: the signature scheme, the address
/// blocklist, the configure-time URL guard, the send-time guard of the real sender (against a live loopback receiver), the
/// payload size cap and the secret format.
/// </summary>
public sealed class WebhookSecurityTests
{
    private static readonly byte[] Body = Encoding.UTF8.GetBytes("{\"hello\":\"world\"}");

    // ── signature ─────────────────────────────────────────────────────────────

    /// <summary>The signature is HMAC-SHA256 over "{timestamp}.{body}" keyed with the secret, as lowercase hex behind "v1=".</summary>
    [Fact]
    public void Signature_is_hmac_sha256_over_timestamp_dot_body()
    {
        const string secret = "whsec_test";
        const long timestamp = 1_700_000_000;

        var signature = WebhookSignature.Sign(secret, timestamp, Body);

        var expected = Convert.ToHexStringLower(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes("1700000000.{\"hello\":\"world\"}")));
        Assert.Equal($"v1={expected}", signature);
    }

    /// <summary>A receiver verifies a fresh, untouched request and rejects a tampered body, a wrong secret and a stale timestamp (replay).</summary>
    [Fact]
    public void Verify_accepts_fresh_valid_requests_and_rejects_tampering_wrong_secret_and_replay()
    {
        var now = DateTimeOffset.UtcNow;
        var timestamp = now.ToUnixTimeSeconds();
        var signature = WebhookSignature.Sign("secret-a", timestamp, Body);
        var tolerance = TimeSpan.FromMinutes(5);

        Assert.True(WebhookSignature.Verify("secret-a", timestamp.ToString(), signature, Body, tolerance, now));
        Assert.False(WebhookSignature.Verify("secret-a", timestamp.ToString(), signature, Encoding.UTF8.GetBytes("{\"hello\":\"evil\"}"), tolerance, now));
        Assert.False(WebhookSignature.Verify("secret-b", timestamp.ToString(), signature, Body, tolerance, now));
        Assert.False(WebhookSignature.Verify("secret-a", timestamp.ToString(), signature, Body, tolerance, now.AddMinutes(10)));
        Assert.False(WebhookSignature.Verify("secret-a", "not-a-number", signature, Body, tolerance, now));
    }

    /// <summary>A generated secret has the whsec_ prefix and 256 bits of entropy, differs every time, and its hint reveals only a few characters.</summary>
    [Fact]
    public void Generated_secrets_are_long_random_and_the_hint_hides_most_of_them()
    {
        var a = WebhookSecret.Generate();
        var b = WebhookSecret.Generate();

        Assert.StartsWith("whsec_", a);
        Assert.NotEqual(a, b);
        Assert.True(a.Length >= 6 + 43);
        var hint = WebhookSecret.Hint(a);
        Assert.True(hint.Length < 20);
        Assert.DoesNotContain(a[8..^4], hint);
    }

    // ── payload ───────────────────────────────────────────────────────────────

    /// <summary>The payload envelope carries the event id, type, UTC time, workspace and the entity reference.</summary>
    [Fact]
    public void Payload_has_the_documented_envelope()
    {
        var eventId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        var json = WebhookPayload.Build(eventId, "user.created", new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero), workspaceId,
            "User", entityId, "Created", null, "{\"email\":\"a@b.c\"}", 65_536);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal(eventId, root.GetProperty("id").GetGuid());
        Assert.Equal("user.created", root.GetProperty("type").GetString());
        Assert.Equal("2026-12-03T10:00:00.000Z", root.GetProperty("createdAt").GetString());
        Assert.Equal(workspaceId, root.GetProperty("workspaceId").GetGuid());
        var data = root.GetProperty("data");
        Assert.Equal("User", data.GetProperty("entityType").GetString());
        Assert.Equal(entityId, data.GetProperty("entityId").GetGuid());
        Assert.Equal("a@b.c", data.GetProperty("details").GetProperty("email").GetString());
        Assert.False(data.GetProperty("truncated").GetBoolean());
    }

    /// <summary>An oversized event keeps its envelope, drops the details and says so (truncated = true) — the body never exceeds the cap.</summary>
    [Fact]
    public void Oversized_payloads_are_truncated_to_the_cap()
    {
        var huge = JsonSerializer.Serialize(new { text = new string('x', 200_000) });

        var json = WebhookPayload.Build(Guid.NewGuid(), "user.updated", DateTimeOffset.UtcNow, Guid.NewGuid(), "User", Guid.NewGuid(), "Updated", null, huge, 65_536);

        Assert.True(Encoding.UTF8.GetByteCount(json) <= 65_536);
        using var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.GetProperty("data").GetProperty("truncated").GetBoolean());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("data").GetProperty("details").ValueKind);
    }

    // ── address blocklist ─────────────────────────────────────────────────────

    /// <summary>Loopback, private, link-local (including the cloud metadata address), CGNAT, multicast, reserved and IPv6 local ranges are all blocked.</summary>
    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("127.9.9.9")]
    [InlineData("10.1.2.3")]
    [InlineData("172.16.0.1")]
    [InlineData("172.31.255.255")]
    [InlineData("192.168.1.1")]
    [InlineData("169.254.169.254")]
    [InlineData("100.64.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("224.0.0.1")]
    [InlineData("255.255.255.255")]
    [InlineData("198.18.0.1")]
    [InlineData("::1")]
    [InlineData("::")]
    [InlineData("fe80::1")]
    [InlineData("fc00::1")]
    [InlineData("fd12:3456::1")]
    [InlineData("ff02::1")]
    [InlineData("::ffff:127.0.0.1")]
    [InlineData("::ffff:10.0.0.1")]
    [InlineData("64:ff9b::7f00:1")]
    [InlineData("2002:7f00:1::")]
    public void Non_public_addresses_are_blocked(string address)
    {
        Assert.True(WebhookAddressRules.IsBlocked(IPAddress.Parse(address)), address);
    }

    /// <summary>Ordinary public unicast addresses are allowed.</summary>
    [Theory]
    [InlineData("93.184.216.34")]
    [InlineData("8.8.8.8")]
    [InlineData("172.32.0.1")]
    [InlineData("100.128.0.1")]
    [InlineData("2606:4700:4700::1111")]
    [InlineData("2a00:1450:4001:81b::200e")]
    public void Public_addresses_are_allowed(string address)
    {
        Assert.False(WebhookAddressRules.IsBlocked(IPAddress.Parse(address)), address);
    }

    // ── configure-time URL guard ──────────────────────────────────────────────

    private static WebhookUrlGuard Guard(bool http = false, bool privateNetworks = false) =>
        new(Options.Create(new WebhookOptions { AllowInsecureHttp = http, AllowPrivateNetworks = privateNetworks }));

    /// <summary>Plain http, loopback, private and metadata targets, local names, embedded credentials and unusual IP spellings are refused when a webhook is saved.</summary>
    [Theory]
    [InlineData("http://example.com/hook")]
    [InlineData("ftp://example.com/hook")]
    [InlineData("not a url")]
    [InlineData("https://127.0.0.1/hook")]
    [InlineData("https://[::1]/hook")]
    [InlineData("https://localhost/hook")]
    [InlineData("https://app.localhost/hook")]
    [InlineData("https://10.0.0.5:8443/hook")]
    [InlineData("https://192.168.0.10/hook")]
    [InlineData("https://169.254.169.254/latest/meta-data")]
    [InlineData("https://metadata.google.internal/computeMetadata/v1/")]
    [InlineData("https://intranet/hook")]
    [InlineData("https://printer.local/hook")]
    [InlineData("https://user:secret@example.com/hook")]
    [InlineData("https://2130706433/hook")]
    [InlineData("https://0x7f.0.0.1/hook")]
    [InlineData("https://[::ffff:127.0.0.1]/hook")]
    public async Task The_url_guard_refuses_unsafe_targets(string url)
    {
        var result = await Guard().ValidateAsync(url);

        Assert.False(result.IsSuccess, url);
        Assert.StartsWith("Webhook.Url", result.Error.Code);
        Assert.True(result.Error.FieldErrors!.ContainsKey("url"));
    }

    /// <summary>A public https URL (an IP literal, so no DNS is needed) is accepted; http is accepted only when AllowInsecureHttp is on, and private targets only with AllowPrivateNetworks.</summary>
    [Fact]
    public async Task The_url_guard_accepts_public_https_and_honours_the_two_relaxing_switches()
    {
        Assert.True((await Guard().ValidateAsync("https://93.184.216.34/hook")).IsSuccess);
        Assert.False((await Guard().ValidateAsync("http://93.184.216.34/hook")).IsSuccess);
        Assert.True((await Guard(http: true).ValidateAsync("http://93.184.216.34/hook")).IsSuccess);
        Assert.False((await Guard(http: true).ValidateAsync("http://127.0.0.1:8080/hook")).IsSuccess);
        Assert.True((await Guard(http: true, privateNetworks: true).ValidateAsync("http://127.0.0.1:8080/hook")).IsSuccess);
    }

    // ── send-time guard of the real sender ────────────────────────────────────

    private static WebhookSender Sender(bool privateNetworks) =>
        new(Options.Create(new WebhookOptions { AllowInsecureHttp = true, AllowPrivateNetworks = privateNetworks, TimeoutSeconds = 3 }));

    /// <summary>Even if a saved URL points at a loopback or IPv4-mapped address (an old row, or a changed setting), the sender refuses to connect: nothing reaches the receiver and the attempt is marked Blocked.</summary>
    [Theory]
    [InlineData("http://127.0.0.1:{0}/hook")]
    [InlineData("http://[::ffff:127.0.0.1]:{0}/hook")]
    [InlineData("http://2130706433:{0}/hook")]
    public async Task The_sender_refuses_to_connect_to_non_public_addresses_at_send_time(string template)
    {
        using var receiver = new FakeWebhookReceiver();
        using var sender = Sender(privateNetworks: false);

        var result = await sender.SendAsync(string.Format(template, receiver.Port), "user.created", Guid.NewGuid(), 1, "v1=x", "{}", CancellationToken.None);

        Assert.True(result.Blocked, result.Error);
        Assert.Null(result.StatusCode);
        Assert.Empty(receiver.Requests);
    }

    /// <summary>A redirect is not followed: the 302 is the outcome (a failed attempt) and the Location target is never contacted.</summary>
    [Fact]
    public async Task The_sender_does_not_follow_redirects()
    {
        using var target = new FakeWebhookReceiver();
        using var receiver = new FakeWebhookReceiver { Respond = _ => new FakeResponse(302, Location: target.Url) };
        using var sender = Sender(privateNetworks: true);

        var result = await sender.SendAsync(receiver.Url, "user.created", Guid.NewGuid(), 1, "v1=x", "{}", CancellationToken.None);

        Assert.Equal(302, result.StatusCode);
        Assert.False(result.IsSuccess);
        Assert.Contains("redirect", result.Error!, StringComparison.OrdinalIgnoreCase);
        Assert.Single(receiver.Requests);
        Assert.Empty(target.Requests);
    }

    /// <summary>A slow endpoint is cut off after the configured timeout and reported as a timeout (a retryable failure), not as a blocked target.</summary>
    [Fact]
    public async Task The_sender_times_out_a_slow_endpoint()
    {
        using var receiver = new FakeWebhookReceiver { Respond = _ => new FakeResponse(200, Delay: TimeSpan.FromSeconds(6)) };
        using var sender = Sender(privateNetworks: true);

        var result = await sender.SendAsync(receiver.Url, "user.created", Guid.NewGuid(), 1, "v1=x", "{}", CancellationToken.None);

        Assert.Null(result.StatusCode);
        Assert.False(result.Blocked);
        Assert.Contains("Timed out", result.Error!);
    }

    /// <summary>The request carries the documented headers and the exact body, and the signature header verifies with the secret.</summary>
    [Fact]
    public async Task The_sender_posts_the_documented_headers_and_the_exact_body()
    {
        using var receiver = new FakeWebhookReceiver();
        using var sender = Sender(privateNetworks: true);
        var deliveryId = Guid.NewGuid();
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        const string body = "{\"id\":\"1\"}";
        var signature = WebhookSignature.Sign("whsec_x", timestamp, Encoding.UTF8.GetBytes(body));

        var result = await sender.SendAsync(receiver.Url, "member.removed", deliveryId, timestamp, signature, body, CancellationToken.None);

        Assert.True(result.IsSuccess, result.Error);
        var request = Assert.Single(receiver.Requests);
        Assert.Equal("POST", request.Method);
        Assert.Equal(body, request.Body);
        Assert.Equal("member.removed", request.Headers["X-Webhook-Event"]);
        Assert.Equal(deliveryId.ToString(), request.Headers["X-Webhook-Delivery"]);
        Assert.Equal(timestamp.ToString(), request.Headers["X-Webhook-Timestamp"]);
        Assert.StartsWith("application/json", request.Headers["Content-Type"]);
        Assert.True(WebhookSignature.Verify("whsec_x", request.Headers["X-Webhook-Timestamp"], request.Headers["X-Webhook-Signature"],
            Encoding.UTF8.GetBytes(request.Body), TimeSpan.FromMinutes(5), DateTimeOffset.UtcNow));
    }
}
