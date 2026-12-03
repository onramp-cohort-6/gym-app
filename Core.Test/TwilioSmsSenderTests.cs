using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;
using Core.Infrastructure.Services;
using Xunit;

namespace Core.Test;

/// <summary>
/// Phase 6 — the real <see cref="TwilioSmsSender"/> against a fake HTTP handler (no network, no Twilio account, so this proves the
/// request shape and the failure handling, not a live delivery): E.164 addressing, Basic auth from the <c>twilio</c> integration row,
/// failure classification (transient versus permanent), and that logs and exception messages never carry the credentials, the message
/// text (it holds the one-time code) or the full phone number.
/// </summary>
public sealed class TwilioSmsSenderTests
{
    private const string AuthToken = "super-secret-auth-token";
    private const string Settings = """{"accountSid":"ACtest123","fromPhoneNumber":"+14155238886"}""";

    // ── addressing ────────────────────────────────────────────────────────────

    /// <summary>A normal send posts to the account's Messages endpoint with Basic auth and plain E.164 From and To (no channel prefix).</summary>
    [Fact]
    public async Task Send_posts_plain_e164_numbers_with_basic_auth()
    {
        var handler = new FakeHandler((_, _) => Json(HttpStatusCode.Created, """{"sid":"SM123","status":"queued"}"""));
        var sender = CreateSender(handler, out _);

        await sender.SendAsync("+15551234567", "Hello there");

        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://api.twilio.com/2010-04-01/Accounts/ACtest123/Messages.json", request.Url);
        Assert.Equal("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("ACtest123:" + AuthToken)), request.Authorization);
        Assert.Equal("+15551234567", request.Form["To"]);
        Assert.Equal("+14155238886", request.Form["From"]);
        Assert.Equal("Hello there", request.Form["Body"]);
    }

    /// <summary>Numbers typed with spaces, dashes, brackets or a 00 prefix are normalised.</summary>
    [Theory]
    [InlineData("+1 (555) 123-4567", "+15551234567")]
    [InlineData("0015551234567", "+15551234567")]
    [InlineData("  +961 3 123 456 ", "+9613123456")]
    public async Task Send_normalises_the_recipient(string typed, string expectedTo)
    {
        var handler = new FakeHandler((_, _) => Json(HttpStatusCode.Created, """{"sid":"SM1","status":"queued"}"""));
        var sender = CreateSender(handler, out _);

        await sender.SendAsync(typed, "Hi");

        Assert.Equal(expectedTo, Assert.Single(handler.Requests).Form["To"]);
    }

    /// <summary>A number that cannot be made E.164 (no country, letters, too short) is refused before any request, as a permanent failure.</summary>
    [Theory]
    [InlineData("0551234567")]
    [InlineData("not a number")]
    [InlineData("+123")]
    [InlineData("")]
    public async Task Send_refuses_an_invalid_recipient_without_calling_twilio(string number)
    {
        var handler = new FakeHandler((_, _) => Json(HttpStatusCode.Created, "{}"));
        var sender = CreateSender(handler, out _);

        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync(number, "Hi"));

        Assert.False(ex.IsTransient);
        Assert.Empty(handler.Requests);
    }

    // ── failure classification ────────────────────────────────────────────────

    /// <summary>Twilio's recipient and route errors are permanent; the exception carries the Twilio code and a safe description that says SMS.</summary>
    [Theory]
    [InlineData(400, 21211)]
    [InlineData(400, 21614)]
    [InlineData(400, 21608)]
    [InlineData(400, 21610)]
    [InlineData(400, 30003)]
    [InlineData(400, 30005)]
    [InlineData(400, 30006)]
    public async Task Recipient_and_route_errors_are_permanent(int http, int code)
    {
        var handler = new FakeHandler((_, _) => Json((HttpStatusCode)http, $$"""{"code":{{code}},"message":"The 'To' number +15551234567 is not valid","status":{{http}}}"""));
        var sender = CreateSender(handler, out _);

        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync("+15551234567", "Hi"));

        Assert.False(ex.IsTransient);
        Assert.Equal(code.ToString(), ex.ProviderCode);
        Assert.Equal(http, ex.HttpStatus);
        Assert.StartsWith("SMS send failed", ex.Message);
        Assert.Contains(code.ToString(), ex.Message);
        Assert.DoesNotContain("15551234567", ex.Message);   // never echoes Twilio's raw message, which may contain the number
    }

    /// <summary>Rate limits, provider outages, timeouts and rejected credentials are worth retrying.</summary>
    [Theory]
    [InlineData(429, null)]
    [InlineData(429, 20429)]
    [InlineData(500, null)]
    [InlineData(503, null)]
    [InlineData(401, 20003)]
    [InlineData(408, null)]
    public async Task Rate_limits_outages_and_credential_errors_are_transient(int http, int? code)
    {
        var body = code is null ? "{}" : $$"""{"code":{{code}},"message":"x","status":{{http}}}""";
        var handler = new FakeHandler((_, _) => Json((HttpStatusCode)http, body));
        var sender = CreateSender(handler, out _);

        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync("+15551234567", "Hi"));

        Assert.True(ex.IsTransient);
    }

    /// <summary>An unknown 4xx with an unparseable body is permanent and does not break classification.</summary>
    [Fact]
    public async Task An_unknown_client_error_with_a_garbage_body_is_permanent()
    {
        var handler = new FakeHandler((_, _) => Json(HttpStatusCode.BadRequest, "<html>not json</html>"));
        var sender = CreateSender(handler, out _);

        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync("+15551234567", "Hi"));

        Assert.False(ex.IsTransient);
        Assert.Null(ex.ProviderCode);
    }

    /// <summary>A network error is transient and wrapped.</summary>
    [Fact]
    public async Task A_network_error_is_transient()
    {
        var handler = new FakeHandler((_, _) => throw new HttpRequestException("connection reset"));
        var sender = CreateSender(handler, out _);

        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync("+15551234567", "Hi"));

        Assert.True(ex.IsTransient);
        Assert.Equal("network", ex.ProviderCode);
    }

    /// <summary>A missing integration row is a transient "not configured" (an admin can fix it); no request is made.</summary>
    [Fact]
    public async Task A_missing_integration_is_a_transient_not_configured_failure()
    {
        var handler = new FakeHandler((_, _) => Json(HttpStatusCode.Created, "{}"));
        var sender = new TwilioSmsSender(new FakeFactory(handler), new FakeSettings(null), new CapturingLogger<TwilioSmsSender>());

        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync("+15551234567", "Hi"));

        Assert.True(ex.IsTransient);
        Assert.Equal("not-configured", ex.ProviderCode);
        Assert.Empty(handler.Requests);
    }

    /// <summary>A sender number that is not a phone number is reported before any request.</summary>
    [Fact]
    public async Task An_invalid_sender_number_is_reported_without_calling_twilio()
    {
        var handler = new FakeHandler((_, _) => Json(HttpStatusCode.Created, "{}"));
        var sender = CreateSender(handler, out _, settings: """{"accountSid":"ACtest123","fromPhoneNumber":"MyBrand"}""");

        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync("+15551234567", "Hi"));

        Assert.True(ex.IsTransient);
        Assert.Equal("invalid-sender", ex.ProviderCode);
        Assert.Empty(handler.Requests);
    }

    /// <summary>Cancelling the caller's token is not a send failure: it propagates unchanged.</summary>
    [Fact]
    public async Task Caller_cancellation_propagates()
    {
        var handler = new FakeHandler((_, ct) => { ct.ThrowIfCancellationRequested(); return Json(HttpStatusCode.Created, "{}"); });
        var sender = CreateSender(handler, out _);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sender.SendAsync("+15551234567", "Hi", cts.Token));
    }

    // ── no secrets in logs ────────────────────────────────────────────────────

    /// <summary>Neither the auth token, the message text, nor the full phone number appears in any log line or exception, for a success or a failure.</summary>
    [Fact]
    public async Task Logs_never_contain_credentials_message_text_or_the_full_number()
    {
        var responses = new Queue<HttpResponseMessage>(
        [
            Json(HttpStatusCode.Created, """{"sid":"SM9","status":"queued"}"""),
            Json(HttpStatusCode.BadRequest, """{"code":21211,"message":"The 'To' number +15551234567 is not a valid phone number","status":400}"""),
        ]);
        var handler = new FakeHandler((_, _) => responses.Dequeue());
        var sender = CreateSender(handler, out var logger);

        await sender.SendAsync("+15551234567", "Your verification code is: 424242");
        var ex = await Assert.ThrowsAsync<SmsSendException>(() => sender.SendAsync("+15551234567", "Your verification code is: 424242"));

        var everything = string.Join("\n", logger.Lines) + "\n" + ex;
        Assert.NotEmpty(logger.Lines);
        Assert.DoesNotContain(AuthToken, everything);
        Assert.DoesNotContain("424242", everything);
        Assert.DoesNotContain("15551234567", everything);
        Assert.Contains("4567", everything);   // the masked number keeps the last four digits
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static TwilioSmsSender CreateSender(FakeHandler handler, out CapturingLogger<TwilioSmsSender> logger, string settings = Settings)
    {
        logger = new CapturingLogger<TwilioSmsSender>();
        return new TwilioSmsSender(new FakeFactory(handler), new FakeSettings(new AppIntegrationCredential(AuthToken, true, settings)), logger);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed record Captured(string Url, string? Authorization, Dictionary<string, string> Form);

    private sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<Captured> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var form = new Dictionary<string, string>();
            if (request.Content is not null)
            {
                foreach (var pair in (await request.Content.ReadAsStringAsync(cancellationToken)).Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = pair.Split('=', 2);
                    form[WebUtility.UrlDecode(parts[0])] = WebUtility.UrlDecode(parts.Length > 1 ? parts[1] : string.Empty);
                }
            }
            Requests.Add(new Captured(request.RequestUri!.ToString(), request.Headers.Authorization?.ToString(), form));
            return respond(request, cancellationToken);
        }
    }

    private sealed class FakeFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FakeSettings(AppIntegrationCredential? credential) : IAppIntegrationSettingsProvider
    {
        public Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default) =>
            Task.FromResult(code == "twilio" ? credential : null);
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<string> Lines { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Add(formatter(state, exception) + (exception is null ? string.Empty : " " + exception));
    }
}
