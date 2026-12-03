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

    /// <summary>Every token a send was attempted for (including the ones that were made to fail), in order.</summary>
    public List<string> Attempted { get; } = [];

    /// <summary>Per-token failure to throw, to model Firebase rejecting a token or having an outage.</summary>
    public Dictionary<string, Exception> FailWith { get; } = [];

    public Task SendAsync(string deviceToken, string title, string message, CancellationToken cancellationToken = default)
    {
        Attempted.Add(deviceToken);
        if (FailWith.TryGetValue(deviceToken, out var failure))
            throw failure;

        LastDeviceToken = deviceToken;
        LastTitle = title;
        LastMessage = message;
        return Task.CompletedTask;
    }
}
