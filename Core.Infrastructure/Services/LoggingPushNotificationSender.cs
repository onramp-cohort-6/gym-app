using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Dev-mode stand-in for a real push provider (Firebase FCM/WebPush VAPID). Logs the message
/// instead of sending it — swap the DI registration for a real IPushNotificationSender when a provider is chosen.
/// </summary>
public sealed class LoggingPushNotificationSender(ILogger<LoggingPushNotificationSender> logger) : IPushNotificationSender
{
    public bool DeliversExternally => false;

    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

    public Task SendAsync(string deviceToken, string title, string message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "[DEV PUSH] DeviceToken={DeviceToken} Title={Title} Message={Message}",
            deviceToken, title, message);
        return Task.CompletedTask;
    }
}
