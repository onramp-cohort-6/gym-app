using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Platform.Queries.GetMfaChannels;

/// <summary>Platform admin: every MFA channel with its switch, whether its service is active and why it cannot be enabled.</summary>
public sealed record GetMfaChannelsQuery : IQuery<IReadOnlyList<MfaChannelStateDto>>;

/// <param name="Reason">Stable code when <see cref="CanEnable"/> is false: <c>Mfa.ServiceInactive</c> or <c>Mfa.FeatureOff</c>; null otherwise.</param>
public sealed record MfaChannelStateDto(
    string Channel,
    bool Enabled,
    bool ServiceActive,
    bool Usable,
    bool CanEnable,
    string? Reason,
    DateTimeOffset? RetiringDeadline);
