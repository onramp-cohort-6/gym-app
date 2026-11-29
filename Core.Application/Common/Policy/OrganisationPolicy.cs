using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Common.Policy;

public sealed class OrganisationPolicy(
    IAppSettingsRepository appSettingsRepository,
    IServiceRegistry serviceRegistry,
    IEmailServiceHealth emailHealth) : IOrganisationPolicy
{
    private Task<PolicySnapshot>? _snapshot;

    public Task<PolicySnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default) =>
        _snapshot ??= BuildAsync(cancellationToken);

    public async Task<bool> IsEnabledAsync(Capability capability, CancellationToken cancellationToken = default) =>
        (await GetSnapshotAsync(cancellationToken)).IsEnabled(capability);

    private async Task<PolicySnapshot> BuildAsync(CancellationToken ct)
    {
        var settings = await appSettingsRepository.GetAsync(ct);
        var activeServices = await serviceRegistry.GetActiveAsync(ct);

        var enabled = new HashSet<Capability>();
        foreach (var capability in Enum.GetValues<Capability>())
        {
            var service = CapabilityMap.ServiceFor(capability);
            var on = service is { } s ? activeServices.Contains(s) : capability != Capability.MfaTotp || settings.MfaFeatureEnabled;
            if (on) enabled.Add(capability);
        }

        // Per-channel platform switches (S7). A retiring channel stays on until its deadline,
        // then reads as off (computed, nothing is rewritten when the deadline passes).
        var now = DateTimeOffset.UtcNow;
        var switches = new Dictionary<MfaChannel, bool>
        {
            [MfaChannel.Totp] = settings.MfaTotpEnabled,
            [MfaChannel.Email] = settings.MfaEmailEnabled,
            [MfaChannel.Sms] = settings.MfaSmsEnabled,
            [MfaChannel.WhatsApp] = settings.MfaWhatsAppEnabled,
            [MfaChannel.PushNotification] = settings.MfaPushEnabled,
        };
        var retiring = settings.MfaRetiringChannel is { } rc && settings.MfaRetireDeadline is { } rd && rd > now
            ? (Channel: (MfaChannel?)rc, Deadline: (DateTimeOffset?)rd)
            : (Channel: null, Deadline: null);
        bool ChannelOn(MfaChannel c) =>
            switches[c] && !(settings.MfaRetiringChannel == c && settings.MfaRetireDeadline is { } d && d <= now);

        var channels = new List<MfaChannel>();
        if (settings.MfaFeatureEnabled)
        {
            if (ChannelOn(MfaChannel.Totp))
                channels.Add(MfaChannel.Totp);
            foreach (var channel in new[] { MfaChannel.Email, MfaChannel.Sms, MfaChannel.WhatsApp, MfaChannel.PushNotification })
            {
                var capability = CapabilityMap.ForMfaChannel(channel)!.Value;
                if (!ChannelOn(channel))
                    enabled.Remove(capability);   // [RequiresCapability] now refuses it too
                else if (enabled.Contains(capability))
                    channels.Add(channel);
            }
        }
        if (!ChannelOn(MfaChannel.Totp))
            enabled.Remove(Capability.MfaTotp);

        return new PolicySnapshot(
            enabled,
            // Suspended automatically while outbound email is failing (S9): a code that cannot arrive must never lock anyone out.
            requireEmailVerification: settings.RequireEmailVerification && enabled.Contains(Capability.EmailVerification) && !emailHealth.IsFailing,
            mfaFeatureEnabled: settings.MfaFeatureEnabled,
            mfaChannels: channels,
            mfaRetiringChannel: retiring.Channel,
            mfaRetireDeadline: retiring.Deadline,
            mfaChannelSwitches: switches,
            forceEmailVerificationAtSignIn: settings.ForceEmailVerificationAtSignIn,
            setupCompleted: settings.SetupCompleted);
    }
}
