using System.Text.Json;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;

namespace Core.Infrastructure.Services;

/// <summary>
/// Real <see cref="IWhatsAppSender"/> backed by Twilio's WhatsApp API — replaces <see cref="LoggingWhatsAppSender"/>
/// when <c>WhatsApp:Provider</c> is <c>"Twilio"</c>. Shares the <c>twilio</c> <c>AppIntegration</c> row with
/// <see cref="TwilioSmsSender"/> (Plan.md Phase 6/10); the differences are the <c>whatsapp:</c> prefix Twilio expects on From/To and
/// the failure handling below.
/// <para>
/// Hardening: both numbers are normalised to E.164 (<see cref="WhatsAppAddress"/>) and an invalid one is refused before any
/// request; the call has a 30 s timeout; every failure is thrown as a <see cref="WhatsAppSendException"/> classified transient
/// (rate limit, provider outage, network, bad credentials an admin may still fix) or permanent (invalid or unreachable recipient,
/// outside the 24-hour window, ...) so the notification outbox knows whether a retry can help. Logs carry the Twilio error code and a
/// masked number only — never the credentials, never Twilio's raw response, never the message text.
/// </para>
/// </summary>
public sealed class TwilioWhatsAppSender(
    IHttpClientFactory httpClientFactory,
    IAppIntegrationSettingsProvider settingsProvider,
    ILogger<TwilioWhatsAppSender> logger) : IWhatsAppSender
{
    /// <summary>Total time one Twilio call may take.</summary>
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    public bool DeliversExternally => true;

    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) =>
        TwilioClientFactory.HasValidSettingsAsync(settingsProvider, cancellationToken);

    public async Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default)
    {
        if (!WhatsAppAddress.TryToTwilioAddress(toPhoneNumber, out var to))
            throw new WhatsAppSendException("The recipient is not a valid international phone number.", isTransient: false, providerCode: "invalid-recipient");
        if (string.IsNullOrWhiteSpace(message))
            throw new WhatsAppSendException("The message is empty.", isTransient: false, providerCode: "empty-message");

        HttpClient client;
        TwilioClientFactory.TwilioSettings settings;
        try
        {
            (client, settings) = await TwilioClientFactory.GetClientAsync(settingsProvider, httpClientFactory, nameof(TwilioWhatsAppSender), cancellationToken);
        }
        catch (Exception ex) when (ex is InvalidOperationException or JsonException)
        {
            // Not configured / unreadable settings: an administrator can fix this, so a later attempt may succeed.
            throw new WhatsAppSendException("The WhatsApp provider is not configured.", isTransient: true, providerCode: "not-configured", inner: ex);
        }

        if (!WhatsAppAddress.TryToTwilioAddress(settings.FromPhoneNumber, out var from))
            throw new WhatsAppSendException("The WhatsApp sender number in the Twilio settings is not a valid phone number.", isTransient: true, providerCode: "invalid-sender");

        var url = $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(settings.AccountSid)}/Messages.json";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);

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
            logger.LogWarning("Twilio WhatsApp send timed out — To={To}", WhatsAppAddress.Mask(to));
            throw new WhatsAppSendException("The WhatsApp provider did not answer in time.", isTransient: true, providerCode: "timeout");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning("Twilio WhatsApp send could not reach Twilio — To={To} Error={Error}", WhatsAppAddress.Mask(to), ex.GetType().Name);
            throw new WhatsAppSendException("The WhatsApp provider could not be reached.", isTransient: true, providerCode: "network", inner: ex);
        }

        using (response)
        {
            var parsed = TwilioResponse.Parse(responseBody);
            if (response.IsSuccessStatusCode)
            {
                logger.LogInformation("WhatsApp message accepted by Twilio — To={To} Sid={Sid} Status={Status}",
                    WhatsAppAddress.Mask(to), parsed.Sid ?? "(none)", parsed.Status ?? "(none)");
                return;
            }

            var httpStatus = (int)response.StatusCode;
            var transient = TwilioErrorClassifier.IsTransient(httpStatus, parsed.Code);
            logger.LogWarning("Twilio WhatsApp send failed — Http={Http} Code={Code} Transient={Transient} To={To}",
                httpStatus, parsed.Code ?? "(none)", transient, WhatsAppAddress.Mask(to));
            throw new WhatsAppSendException(
                TwilioErrorClassifier.Describe(httpStatus, parsed.Code), transient, httpStatus, parsed.Code);
        }
    }

    /// <summary>The few Twilio response fields we read; everything else (including <c>message</c>, which may echo the number) is ignored.</summary>
    internal readonly record struct TwilioResponse(string? Sid, string? Status, string? Code)
    {
        public static TwilioResponse Parse(string? body)
        {
            if (string.IsNullOrWhiteSpace(body)) return default;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return default;
                return new TwilioResponse(
                    ReadString(doc.RootElement, "sid"),
                    ReadString(doc.RootElement, "status"),
                    ReadString(doc.RootElement, "code") ?? ReadString(doc.RootElement, "error_code"));
            }
            catch (JsonException)
            {
                return default;
            }
        }

        private static string? ReadString(JsonElement root, string name)
        {
            if (!root.TryGetProperty(name, out var value)) return null;
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                _ => null
            };
        }
    }
}

/// <summary>Decides whether a Twilio failure is worth retrying and words it for the outbox.</summary>
public static class TwilioErrorClassifier
{
    // Twilio error codes that no retry can fix: the recipient, the sender setup or the conversation window is wrong.
    private static readonly HashSet<string> Permanent =
    [
        "21211", // invalid 'To' number
        "21214", // 'To' number cannot be reached
        "21408", // permission to send to this region not enabled
        "21610", // recipient opted out
        "21612", // cannot route to this number
        "21614", // 'To' is not a valid mobile number
        "63003", // channel could not find the 'To' address
        "63007", // channel could not find the 'From' address
        "63015", // sandbox: the recipient has not joined the sandbox
        "63016", // outside the 24-hour window and no approved template
        "63024", // invalid message recipient
        // SMS (Phase 6): the number, the handset or the route will not work however often it is retried.
        "21215", // geographic permission not enabled for this region
        "21606", // 'From' number is not an SMS-capable number of this account
        "21608", // trial account: the recipient number is not verified in Twilio
        "21611", // 'From' number has no capacity for this message
        "30003", // unreachable handset
        "30004", // message blocked
        "30005", // unknown destination handset
        "30006", // landline or unreachable carrier
    ];

    // Twilio error codes that are about volume, not about the message: a later attempt may go through.
    private static readonly HashSet<string> Transient =
    [
        "20429", // too many requests
        "63018", // channel rate limit exceeded
        "63038", // daily message limit reached
    ];

    public static bool IsTransient(int httpStatus, string? twilioCode)
    {
        if (twilioCode is not null)
        {
            if (Permanent.Contains(twilioCode)) return false;
            if (Transient.Contains(twilioCode)) return true;
        }
        // 429/408/5xx are the provider's or the network's problem; 401/403 are credentials an administrator may still fix.
        return httpStatus is 408 or 429 or 401 or 403 || httpStatus >= 500;
    }

    /// <summary>A short, safe sentence (no raw provider text, no numbers) for the outbox's <c>LastError</c>.</summary>
    public static string Describe(int httpStatus, string? twilioCode) => Describe(httpStatus, twilioCode, "WhatsApp");

    /// <summary>Same, worded for <paramref name="channel"/> (<c>"WhatsApp"</c> or <c>"SMS"</c>).</summary>
    public static string Describe(int httpStatus, string? twilioCode, string channel)
    {
        var reason = twilioCode switch
        {
            "21211" or "21214" or "21614" or "63024" or "63003" => $"the recipient number is not valid or cannot be reached on {channel}",
            "63015" => "the recipient has not joined the WhatsApp sandbox",
            "63016" => "the message is outside the 24-hour conversation window and needs an approved template",
            "21610" => "the recipient opted out",
            "21408" or "21612" or "21215" => "sending to this region is not enabled",
            "63007" => "the WhatsApp sender number is not set up in Twilio",
            "21606" or "21611" => "the SMS sender number is not set up for this message in Twilio",
            "21608" => "the Twilio trial account can only text verified numbers",
            "30003" or "30005" or "30006" => "the handset cannot be reached by text message",
            "30004" => "the message was blocked",
            "20429" or "63018" or "63038" => "Twilio's rate or daily limit was reached",
            _ => httpStatus switch
            {
                401 or 403 => "Twilio rejected the credentials",
                429 => "Twilio is rate limiting requests",
                >= 500 => "Twilio had a server error",
                _ => "Twilio refused the message"
            }
        };
        return twilioCode is null
            ? $"{channel} send failed (HTTP {httpStatus}): {reason}."
            : $"{channel} send failed (HTTP {httpStatus}, Twilio error {twilioCode}): {reason}.";
    }
}
