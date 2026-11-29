using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Real <see cref="ISmsSender"/> backed by Twilio's REST API — replaces <see cref="LoggingSmsSender"/>
/// when <c>Sms:Provider</c> is <c>"Twilio"</c>. Shares the <c>twilio</c> <c>AppIntegration</c> row with
/// <see cref="TwilioWhatsAppSender"/> — one Twilio account, two send methods (see Plan.md Phase 18).
/// No Twilio SDK dependency — a single Basic-Auth form-encoded POST doesn't need one.
/// </summary>
public sealed class TwilioSmsSender(
    IHttpClientFactory httpClientFactory,
    IAppIntegrationSettingsProvider settingsProvider,
    ILogger<TwilioSmsSender> logger) : ISmsSender
{
    public bool DeliversExternally => true;

    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) =>
        TwilioClientFactory.HasValidSettingsAsync(settingsProvider, cancellationToken);

    public async Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await TwilioClientFactory.GetClientAsync(settingsProvider, httpClientFactory, nameof(TwilioSmsSender), cancellationToken);

        var url = $"https://api.twilio.com/2010-04-01/Accounts/{settings.AccountSid}/Messages.json";
        var response = await client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["To"] = toPhoneNumber,
            ["From"] = settings.FromPhoneNumber,
            ["Body"] = message,
        }), cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError("Twilio SMS send failed — Status={Status} To={To} Body={Body}", response.StatusCode, toPhoneNumber, responseBody);
            throw new InvalidOperationException($"Twilio returned {(int)response.StatusCode}: {responseBody}");
        }

        logger.LogInformation("SMS sent via Twilio — To={To}", toPhoneNumber);
    }
}

/// <summary>Shared client/credential setup for the two Twilio-backed senders.</summary>
internal static class TwilioClientFactory
{
    private const string IntegrationCode = "twilio";

    /// <summary>Cheap presence check (auth token, account sid, from number) — never calls Twilio.</summary>
    public static async Task<bool> HasValidSettingsAsync(IAppIntegrationSettingsProvider settingsProvider, CancellationToken cancellationToken)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken);
        if (credential is null || string.IsNullOrWhiteSpace(credential.Secret) || string.IsNullOrWhiteSpace(credential.SettingsJson))
            return false;
        try
        {
            var settings = JsonSerializer.Deserialize<TwilioSettings>(credential.SettingsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            return !string.IsNullOrWhiteSpace(settings?.AccountSid) && !string.IsNullOrWhiteSpace(settings.FromPhoneNumber);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static async Task<(HttpClient Client, TwilioSettings Settings)> GetClientAsync(
        IAppIntegrationSettingsProvider settingsProvider,
        IHttpClientFactory httpClientFactory,
        string clientName,
        CancellationToken cancellationToken)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken)
            ?? throw new InvalidOperationException(
                "Twilio isn't configured or is disabled — set it up via the Integrations settings page first.");

        if (string.IsNullOrEmpty(credential.SettingsJson))
            throw new InvalidOperationException("Twilio is missing its settings (accountSid, fromPhoneNumber).");

        var settings = JsonSerializer.Deserialize<TwilioSettings>(
            credential.SettingsJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Twilio settings failed to parse.");

        var client = httpClientFactory.CreateClient(clientName);
        var basicAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.AccountSid}:{credential.Secret}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", basicAuth);

        return (client, settings);
    }

    public sealed record TwilioSettings(string AccountSid, string FromPhoneNumber);
}
