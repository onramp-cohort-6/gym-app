using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;

namespace Core.Infrastructure.Services;

/// <summary>
/// Real <see cref="IPushNotificationSender"/> backed by Firebase Cloud Messaging's HTTP v1 API —
/// replaces <see cref="LoggingPushNotificationSender"/> when <c>Push:Provider</c> is
/// <c>"Firebase"</c>. FCM v1 (unlike the deprecated legacy server-key API) authenticates via a
/// short-lived OAuth2 access token minted from a service-account key — <c>Google.Apis.Auth</c>
/// handles that exchange; credentials (project id, service-account JSON) come from the
/// <c>firebase-push</c> <c>AppIntegration</c> row, never <c>appsettings.json</c>.
/// </summary>
public sealed class FirebasePushSender(
    IHttpClientFactory httpClientFactory,
    IAppIntegrationSettingsProvider settingsProvider,
    ILogger<FirebasePushSender> logger) : IPushNotificationSender
{
    public bool DeliversExternally => true;

    public async Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken);
        if (credential is null || string.IsNullOrWhiteSpace(credential.Secret) || string.IsNullOrWhiteSpace(credential.SettingsJson))
            return false;
        try
        {
            var settings = JsonSerializer.Deserialize<FirebaseSettings>(credential.SettingsJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            using var key = JsonDocument.Parse(credential.Secret);
            return !string.IsNullOrWhiteSpace(settings?.ProjectId) && key.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private const string IntegrationCode = "firebase-push";
    private static readonly string[] Scopes = ["https://www.googleapis.com/auth/firebase.messaging"];

    public async Task SendAsync(string deviceToken, string title, string message, CancellationToken cancellationToken = default)
    {
        var credential = await settingsProvider.GetAsync(IntegrationCode, cancellationToken)
            ?? throw new InvalidOperationException(
                "Firebase push isn't configured or is disabled — set it up via the Integrations settings page first.");

        if (string.IsNullOrEmpty(credential.SettingsJson))
            throw new InvalidOperationException("Firebase push is missing its settings (projectId).");

        var settings = JsonSerializer.Deserialize<FirebaseSettings>(
            credential.SettingsJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Firebase push settings failed to parse.");

        // credential.Secret holds the full service-account JSON key (the "download JSON key" file
        // from Firebase console → Project Settings → Service Accounts), not a plain string secret.
        var googleCredential = GoogleCredential.FromJson(credential.Secret).CreateScoped(Scopes);
        var accessToken = await googleCredential.UnderlyingCredential.GetAccessTokenForRequestAsync(cancellationToken: cancellationToken);

        var client = httpClientFactory.CreateClient(nameof(FirebasePushSender));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var url = $"https://fcm.googleapis.com/v1/projects/{settings.ProjectId}/messages:send";
        var response = await client.PostAsJsonAsync(url, new
        {
            message = new
            {
                token = deviceToken,
                notification = new { title, body = message },
            },
        }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            var failure = FcmErrorClassifier.Classify((int)response.StatusCode, responseBody);
            // The device token and Firebase's raw body (which can echo the token) are never logged or put in the message.
            logger.LogWarning("Firebase push send failed — Status={Status} Code={Code} TokenInvalid={TokenInvalid} Device={Device}",
                response.StatusCode, failure.ProviderCode, failure.IsTokenInvalid, PushRecipient.Hint(deviceToken));
            throw failure;
        }

        logger.LogInformation("Push notification sent via Firebase — Device={Device}", PushRecipient.Hint(deviceToken));
    }

    private sealed record FirebaseSettings(string ProjectId);
}
