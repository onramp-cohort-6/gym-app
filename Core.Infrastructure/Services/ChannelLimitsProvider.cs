using Core.Application.Common.Interfaces;
using Core.Application.Common.Limits;

namespace Core.Infrastructure.Services;

/// <summary>Reads the send limits from the integration rows' plain-text settings (defaults when unset).</summary>
public sealed class ChannelLimitsProvider(IAppIntegrationSettingsProvider settingsProvider) : IChannelLimitsProvider
{
    public async Task<EmailLimits> GetEmailAsync(CancellationToken cancellationToken = default)
    {
        var credential = await settingsProvider.GetAsync("resend-email", cancellationToken);
        return ChannelLimitsParser.ParseEmail(credential?.SettingsJson);
    }

    public async Task<MessagingLimits> GetMessagingAsync(CancellationToken cancellationToken = default)
    {
        var twilio = await settingsProvider.GetAsync("twilio", cancellationToken);
        var firebase = await settingsProvider.GetAsync("firebase-push", cancellationToken);
        return ChannelLimitsParser.ParseTwilio(twilio?.SettingsJson)
            with { PushCooldown = ChannelLimitsParser.ParsePushCooldown(firebase?.SettingsJson) };
    }
}
