using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Real <see cref="IEmailSender"/> backed by Resend's HTTP API — replaces
/// <see cref="LoggingEmailSender"/> when <c>Email:Provider</c> is <c>"Resend"</c>. Credentials
/// (API key, default from-address) are read at call time from the <c>resend-email</c>
/// <c>AppIntegration</c> row via <see cref="IAppIntegrationSettingsProvider"/>, never from
/// <c>appsettings.json</c> — same pattern as <c>CloudflareFileStorageService</c>. No Resend SDK
/// package needed — it's a single POST with a bearer token, not worth a dependency for.
/// </summary>
public sealed class ResendEmailSender(
    IHttpClientFactory httpClientFactory,
    IAppIntegrationSettingsProvider settingsProvider,
    ILogger<ResendEmailSender> logger) : IEmailSender
{
    public bool DeliversExternally => true;

    public async Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken);
        if (credential is null || string.IsNullOrWhiteSpace(credential.Secret) || string.IsNullOrWhiteSpace(credential.SettingsJson))
            return false;
        try
        {
            var settings = JsonSerializer.Deserialize<ResendSettings>(credential.SettingsJson, JsonOptions);
            return !string.IsNullOrWhiteSpace(settings?.DefaultFrom);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private const string IntegrationCode = "resend-email";
    private const string ApiUrl = "https://api.resend.com/emails";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        var (secret, from) = await LoadCredentialAsync(cancellationToken);

        await PostAsync(secret, new
        {
            from,
            to = new[] { toEmail },
            subject,
            html = body,
        }, toEmail, subject, cancellationToken);
    }

    /// <summary>HTML plus a plain-text alternative in one multipart message (see <see cref="IEmailSender"/>).</summary>
    public async Task SendAsync(string toEmail, string subject, string html, string? plainText, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(plainText))
        {
            await SendAsync(toEmail, subject, html, cancellationToken);
            return;
        }

        var (secret, from) = await LoadCredentialAsync(cancellationToken);

        await PostAsync(secret, new
        {
            from,
            to = new[] { toEmail },
            subject,
            html,
            text = plainText,
        }, toEmail, subject, cancellationToken);
    }

    /// <summary>
    /// Sends a published Resend template. The payload carries <c>template</c> (alias + variables)
    /// and the subject, and never <c>html</c>/<c>text</c> — Resend rejects a template combined with
    /// either. The request's <c>from</c> and <c>subject</c> override the template's defaults. The
    /// variable VALUES (they hold one-time codes) are never logged.
    /// </summary>
    public async Task SendTemplateAsync(string toEmail, TemplateEmail message, CancellationToken cancellationToken = default)
    {
        var (secret, from) = await LoadCredentialAsync(cancellationToken);

        await PostAsync(secret, new
        {
            from,
            to = new[] { toEmail },
            subject = message.Subject,
            template = new
            {
                id = message.TemplateAlias,
                variables = message.Variables,
            },
        }, toEmail, message.Subject, cancellationToken);
    }

    private async Task<(string Secret, string From)> LoadCredentialAsync(CancellationToken cancellationToken)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken)
            ?? throw new InvalidOperationException(
                "Resend isn't configured or is disabled — set it up via the Integrations settings page first.");

        if (string.IsNullOrEmpty(credential.SettingsJson))
            throw new InvalidOperationException("Resend is missing its settings (defaultFrom, defaultFromDisplayName).");

        var settings = JsonSerializer.Deserialize<ResendSettings>(credential.SettingsJson, JsonOptions)
            ?? throw new InvalidOperationException("Resend settings failed to parse.");

        var from = string.IsNullOrEmpty(settings.DefaultFromDisplayName)
            ? settings.DefaultFrom
            : $"{settings.DefaultFromDisplayName} <{settings.DefaultFrom}>";

        return (credential.Secret, from);
    }

    private async Task PostAsync(string secret, object payload, string toEmail, string subject, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(nameof(ResendEmailSender));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret);

        var response = await client.PostAsJsonAsync(ApiUrl, payload, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError(
                "Resend send failed — Status={Status} To={To} Body={Body}",
                response.StatusCode, toEmail, responseBody);
            throw new InvalidOperationException($"Resend returned {(int)response.StatusCode}: {responseBody}");
        }

        logger.LogInformation("Email sent via Resend — To={To} Subject={Subject}", toEmail, subject);
    }

    private sealed record ResendSettings(string DefaultFrom, string? DefaultFromDisplayName);
}
