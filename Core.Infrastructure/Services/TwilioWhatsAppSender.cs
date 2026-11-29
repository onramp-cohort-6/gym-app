using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Real <see cref="IWhatsAppSender"/> backed by Twilio's WhatsApp Business API — replaces
/// <see cref="LoggingWhatsAppSender"/> when <c>WhatsApp:Provider</c> is <c>"Twilio"</c>. Shares the
/// same <c>twilio</c> credentials as <see cref="TwilioSmsSender"/>; the only difference is the
/// <c>whatsapp:</c> prefix Twilio's API expects on the From/To numbers (see Plan.md Phase 18).
/// </summary>
public sealed class TwilioWhatsAppSender(
    IHttpClientFactory httpClientFactory,
    IAppIntegrationSettingsProvider settingsProvider,
    ILogger<TwilioWhatsAppSender> logger) : IWhatsAppSender
{
    public bool DeliversExternally => true;

    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) =>
        TwilioClientFactory.HasValidSettingsAsync(settingsProvider, cancellationToken);

    public async Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default)
    {
        var (client, settings) = await TwilioClientFactory.GetClientAsync(settingsProvider, httpClientFactory, nameof(TwilioWhatsAppSender), cancellationToken);

        var url = $"https://api.twilio.com/2010-04-01/Accounts/{settings.AccountSid}/Messages.json";
        var response = await client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["To"] = $"whatsapp:{toPhoneNumber}",
            ["From"] = $"whatsapp:{settings.FromPhoneNumber}",
            ["Body"] = message,
        }), cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError("Twilio WhatsApp send failed — Status={Status} To={To} Body={Body}", response.StatusCode, toPhoneNumber, responseBody);
            throw new InvalidOperationException($"Twilio returned {(int)response.StatusCode}: {responseBody}");
        }

        logger.LogInformation("WhatsApp message sent via Twilio — To={To}", toPhoneNumber);
    }
}
