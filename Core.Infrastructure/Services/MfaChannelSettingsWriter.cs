using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Services;

public sealed class MfaChannelSettingsWriter(IAppSettingsRepository appSettingsRepository) : IMfaChannelSettingsWriter
{
    public async Task SetSwitchAsync(MfaChannel channel, bool enabled, CancellationToken cancellationToken = default)
    {
        var settings = await appSettingsRepository.GetAsync(cancellationToken);
        switch (channel)
        {
            case MfaChannel.Totp: settings.MfaTotpEnabled = enabled; break;
            case MfaChannel.Email: settings.MfaEmailEnabled = enabled; break;
            case MfaChannel.Sms: settings.MfaSmsEnabled = enabled; break;
            case MfaChannel.WhatsApp: settings.MfaWhatsAppEnabled = enabled; break;
            case MfaChannel.PushNotification: settings.MfaPushEnabled = enabled; break;
        }

        if (settings.MfaRetiringChannel == channel)
        {
            settings.MfaRetiringChannel = null;
            settings.MfaRetireDeadline = null;
        }

        await appSettingsRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task StartRetireAsync(MfaChannel channel, DateTimeOffset deadline, CancellationToken cancellationToken = default)
    {
        var settings = await appSettingsRepository.GetAsync(cancellationToken);
        settings.MfaRetiringChannel = channel;
        settings.MfaRetireDeadline = deadline;
        await appSettingsRepository.SaveChangesAsync(cancellationToken);
    }
}
