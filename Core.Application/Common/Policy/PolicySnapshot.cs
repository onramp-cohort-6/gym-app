using Core.Domain.Identity;

namespace Core.Application.Common.Policy;

/// <summary>An immutable answer to "what is allowed right now", read once per request.</summary>
public sealed class PolicySnapshot(
    IReadOnlySet<Capability> enabled,
    bool requireEmailVerification,
    bool mfaFeatureEnabled,
    IReadOnlyList<MfaChannel> mfaChannels,
    MfaChannel? mfaRetiringChannel = null,
    DateTimeOffset? mfaRetireDeadline = null,
    IReadOnlyDictionary<MfaChannel, bool>? mfaChannelSwitches = null,
    bool forceEmailVerificationAtSignIn = false,
    bool setupCompleted = false)
{
    public bool IsEnabled(Capability capability) => enabled.Contains(capability);

    public IReadOnlyCollection<Capability> EnabledCapabilities => enabled;

    /// <summary>Effective value: the stored flag AND the email capability. Off whenever email can't be delivered.</summary>
    public bool RequireEmailVerification { get; } = requireEmailVerification;

    /// <summary>Effective sign-in gate (S9): the stored switch AND the effective <see cref="RequireEmailVerification"/>.</summary>
    public bool ForceEmailVerificationAtSignIn { get; } = forceEmailVerificationAtSignIn && requireEmailVerification;

    /// <summary>The first-run setup wizard has been completed by the platform admin.</summary>
    public bool SetupCompleted { get; } = setupCompleted;

    /// <summary>The app-wide MFA switch (<c>AppSettings.MfaFeatureEnabled</c>).</summary>
    public bool MfaFeatureEnabled { get; } = mfaFeatureEnabled;

    /// <summary>MFA channels usable right now: empty when MFA is off app-wide, otherwise Totp plus every channel whose service is active.</summary>
    public IReadOnlyList<MfaChannel> MfaChannels { get; } = mfaChannels;

    /// <summary>The channel being retired and its deadline, only while the deadline is still ahead; otherwise null.</summary>
    public MfaChannel? MfaRetiringChannel { get; } = mfaRetiringChannel;

    public DateTimeOffset? MfaRetireDeadline { get; } = mfaRetireDeadline;

    /// <summary>The stored platform switch of every MFA channel (independent of whether its service is active).</summary>
    public IReadOnlyDictionary<MfaChannel, bool> MfaChannelSwitches { get; } = mfaChannelSwitches ?? new Dictionary<MfaChannel, bool>();

}
