using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMyPushDevices;

/// <summary>The caller's own registered push devices. Deliberately not capability-gated: a user can always see and clean up their devices.</summary>
public sealed record GetMyPushDevicesQuery : IQuery<IReadOnlyList<PushDeviceResponse>>;

/// <summary>One registered device. The token itself is never returned, only a short hint to tell devices apart.</summary>
public sealed record PushDeviceResponse(
    Guid Id,
    string Platform,
    string? Name,
    string TokenHint,
    DateTimeOffset LastSeenAt,
    DateTimeOffset CreatedAt);
