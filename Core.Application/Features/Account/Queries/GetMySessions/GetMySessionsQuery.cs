using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMySessions;

[RequiresFeature(FeatureRegistry.Keys.Sessions)]
public sealed record GetMySessionsQuery : IQuery<IReadOnlyList<SessionResponse>>;

/// <summary>
/// One active session. <c>IsSuspicious</c>/<c>AnomalyReasons</c> are the Phase 18 rotation signal
/// (<c>UserAgentChanged</c>, <c>RotationBurst</c>, <c>NetworkHopping</c>) — advisory only.
/// </summary>
public sealed record SessionResponse(
    Guid SessionId,
    string? IpAddress,
    string? UserAgent,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool IsCurrentSession,
    bool IsSuspicious,
    IReadOnlyList<string> AnomalyReasons);
