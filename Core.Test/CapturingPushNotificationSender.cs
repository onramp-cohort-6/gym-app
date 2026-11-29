using Core.Application.Common.Interfaces;

namespace Core.Test;

/// <summary>Test double that records the last push notification instead of sending it, so tests can recover an OTP code.</summary>
internal sealed class CapturingPushNotificationSender : IPushNotificationSender
{
    public bool Active { get; init; } = true;
    public bool DeliversExternally => Active;
    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(Active);

    public string? LastDeviceToken { get; private set; }
    public string? LastTitle { get; private set; }
    public string? LastMessage { get; private set; }

    public Task SendAsync(string deviceToken, string title, string message, CancellationToken cancellationToken = default)
    {
        LastDeviceToken = deviceToken;
        LastTitle = title;
        LastMessage = message;
        return Task.CompletedTask;
    }
}
