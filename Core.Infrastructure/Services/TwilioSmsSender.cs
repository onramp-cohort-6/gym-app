using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;

namespace Core.Infrastructure.Services;

/// <summary>
/// Real <see cref="ISmsSender"/> backed by Twilio's REST API — replaces <see cref="LoggingSmsSender"/>
/// when <c>Sms:Provider</c> is <c>"Twilio"</c>. Shares the <c>twilio</c> <c>AppIntegration</c> row with
/// <see cref="TwilioWhatsAppSender"/> — one Twilio account, two send methods (see Plan.md Phase 6).
/// No Twilio SDK dependency — a single Basic-Auth form-encoded POST doesn't need one.
/// <para>
/// Hardened like the WhatsApp sender: both numbers are normalised to E.164 (<see cref="WhatsAppAddress"/>) and an invalid one is
/// refused before any request; the call has a 30 s timeout; every failure is thrown as an <see cref="SmsSendException"/> classified
/// transient (rate limit, provider outage, network, bad credentials an admin may still fix) or permanent (invalid or unreachable
/// recipient, ...) by <see cref="TwilioErrorClassifier"/>. Logs carry the Twilio error code and a masked number only — never the
/// credentials, never Twilio's raw response (which can echo the number), never the message text (it holds a one-time code).
/// This code path has been exercised against a fake HTTP handler only; no real Twilio account has been used.
/// </para>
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
        if (!WhatsAppAddress.TryNormalize(toPhoneNumber, out var to))
            throw new SmsSendException("The recipient is not a valid international phone number.", isTransient: false, providerCode: "invalid-recipient");
        if (string.IsNullOrWhiteSpace(message))
            throw new SmsSendException("The message is empty.", isTransient: false, providerCode: "empty-message");

        HttpClient client;
        TwilioClientFactory.TwilioSettings settings;
        try
        {
            (client, settings) = await TwilioClientFactory.GetClientAsync(settingsProvider, httpClientFactory, nameof(TwilioSmsSender), cancellationToken);
        }
        catch (Exception ex) when (ex is InvalidOperationException or JsonException)
        {
            // Not configured / unreadable settings: an administrator can fix this, so a later attempt may succeed.
            throw new SmsSendException("The SMS provider is not configured.", isTransient: true, providerCode: "not-configured", inner: ex);
        }

        if (!WhatsAppAddress.TryNormalize(settings.FromPhoneNumber, out var from))
            throw new SmsSendException("The SMS sender number in the Twilio settings is not a valid phone number.", isTransient: true, providerCode: "invalid-sender");

        var url = $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(settings.AccountSid)}/Messages.json";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TwilioWhatsAppSender.RequestTimeout);

        HttpResponseMessage response;
        string responseBody;
        try
        {
            response = await client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = to,
                ["From"] = from,
                ["Body"] = message,
            }), timeout.Token);
            responseBody = await response.Content.ReadAsStringAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Twilio SMS send timed out — To={To}", WhatsAppAddress.Mask(to));
            throw new SmsSendException("The SMS provider did not answer in time.", isTransient: true, providerCode: "timeout");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Twilio SMS send could not reach Twilio — To={To} Error={Error}", WhatsAppAddress.Mask(to), ex.GetType().Name);
            throw new SmsSendException("The SMS provider could not be reached.", isTransient: true, providerCode: "network", inner: ex);
        }

        using (response)
        {
            var parsed = TwilioWhatsAppSender.TwilioResponse.Parse(responseBody);
            if (response.IsSuccessStatusCode)
            {
                logger.LogInformation("SMS accepted by Twilio — To={To} Sid={Sid} Status={Status}",
                    WhatsAppAddress.Mask(to), parsed.Sid ?? "(none)", parsed.Status ?? "(none)");
                return;
            }

            var httpStatus = (int)response.StatusCode;
            var transient = TwilioErrorClassifier.IsTransient(httpStatus, parsed.Code);
            logger.LogWarning("Twilio SMS send failed — Http={Http} Code={Code} Transient={Transient} To={To}",
                httpStatus, parsed.Code ?? "(none)", transient, WhatsAppAddress.Mask(to));
            throw new SmsSendException(
                TwilioErrorClassifier.Describe(httpStatus, parsed.Code, "SMS"), transient, httpStatus, parsed.Code);
        }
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
