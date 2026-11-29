using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Policy.Queries.GetMyPolicy;

public sealed record GetMyPolicyQuery : IQuery<MyPolicyResponse>, IAllowDuringEmailVerification;

/// <summary>
/// A hint for the UI — the API gate is the truth. Capability keys are camelCased enum names;
/// never exposes provider names or settings.
/// <c>Features</c> are the feature-registry keys usable by the caller in the session organisation
/// (platform, organisation and membership switches combined by <c>IFeatureGate</c>).
/// </summary>
public sealed record MyPolicyResponse(
    IReadOnlyDictionary<string, bool> Capabilities,
    IReadOnlyList<string> MfaChannels,
    MfaChannelRetiringDto? MfaChannelRetiring = null,
    bool MustVerifyEmail = false,
    IReadOnlyList<string>? Features = null,
    bool SetupRequired = false);

/// <summary>A channel that is being switched off: usable until <see cref="Deadline"/> (UTC).</summary>
public sealed record MfaChannelRetiringDto(string Channel, DateTimeOffset Deadline);
