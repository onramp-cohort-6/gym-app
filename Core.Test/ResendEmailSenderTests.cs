using Xunit;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Infrastructure.Services;

namespace Core.Test;

/// <summary>
/// Pins the exact request Resend receives. No network and no database: a stub HTTP handler
/// records the request. A real send needs the real key and is done by the owner against a
/// local database (see the S8 notes in README).
/// </summary>
public class ResendEmailSenderTests
{
    private const string Key = "re_test_key_not_real";
    private const string Settings = "{\"defaultFrom\":\"noreply@mail.example.com\",\"defaultFromDisplayName\":\"App\"}";

    private sealed class StubHandler(HttpStatusCode status = HttpStatusCode.OK, string responseBody = "{\"id\":\"x\"}") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(responseBody) };
        }
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubSettings(AppIntegrationCredential? credential) : IAppIntegrationSettingsProvider
    {
        public Task<AppIntegrationCredential?> GetAsync(string code, CancellationToken cancellationToken = default) =>
            Task.FromResult(code == "resend-email" ? credential : null);
    }

    private static ResendEmailSender Sender(StubHandler handler, AppIntegrationCredential? credential = null) =>
        new(new StubFactory(handler), new StubSettings(credential ?? new AppIntegrationCredential(Key, true, Settings)),
            NullLogger<ResendEmailSender>.Instance);

    private static TemplateEmail Message() => new(
        "Your App verification code", "code-email",
        new Dictionary<string, string> { ["CODE"] = "482913", ["TITLE"] = "Verify your email" });

    [Fact]
    public async Task Template_send_posts_the_alias_variables_subject_and_from_and_no_html()
    {
        var handler = new StubHandler();

        await Sender(handler).SendTemplateAsync("to@example.com", Message());

        Assert.Equal(HttpMethod.Post, handler.Request!.Method);
        Assert.Equal("https://api.resend.com/emails", handler.Request.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization!.Scheme);
        Assert.Equal(Key, handler.Request.Headers.Authorization.Parameter);

        using var json = JsonDocument.Parse(handler.Body!);
        var root = json.RootElement;
        Assert.Equal("App <noreply@mail.example.com>", root.GetProperty("from").GetString());
        Assert.Equal("to@example.com", root.GetProperty("to")[0].GetString());
        Assert.Equal("Your App verification code", root.GetProperty("subject").GetString());
        Assert.Equal("code-email", root.GetProperty("template").GetProperty("id").GetString());
        Assert.Equal("482913", root.GetProperty("template").GetProperty("variables").GetProperty("CODE").GetString());
        // Resend rejects a template combined with html/text/react.
        Assert.False(root.TryGetProperty("html", out _));
        Assert.False(root.TryGetProperty("text", out _));
        Assert.False(root.TryGetProperty("react", out _));
    }

    [Fact]
    public async Task Plain_send_still_posts_html_and_no_template()
    {
        var handler = new StubHandler();

        await Sender(handler).SendAsync("to@example.com", "Subject", "<p>Hi</p>");

        using var json = JsonDocument.Parse(handler.Body!);
        Assert.Equal("<p>Hi</p>", json.RootElement.GetProperty("html").GetString());
        Assert.False(json.RootElement.TryGetProperty("template", out _));
    }

    [Fact]
    public async Task A_from_address_without_a_display_name_is_sent_as_is()
    {
        var handler = new StubHandler();
        var sender = Sender(handler, new AppIntegrationCredential(Key, true, "{\"defaultFrom\":\"noreply@mail.example.com\"}"));

        await sender.SendTemplateAsync("to@example.com", Message());

        using var json = JsonDocument.Parse(handler.Body!);
        Assert.Equal("noreply@mail.example.com", json.RootElement.GetProperty("from").GetString());
    }

    [Fact]
    public async Task A_provider_rejection_throws_with_the_status_and_never_the_api_key()
    {
        var handler = new StubHandler(HttpStatusCode.UnprocessableEntity, "{\"message\":\"Missing variable CODE\"}");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Sender(handler).SendTemplateAsync("to@example.com", Message()));

        Assert.Contains("422", ex.Message);
        Assert.DoesNotContain(Key, ex.Message);
    }

    [Fact]
    public async Task Sending_without_a_configured_integration_fails_clearly_and_makes_no_request()
    {
        var handler = new StubHandler();
        var sender = new ResendEmailSender(new StubFactory(handler), new StubSettings(null), NullLogger<ResendEmailSender>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sender.SendTemplateAsync("to@example.com", Message()));

        Assert.Null(handler.Request);
    }
}
