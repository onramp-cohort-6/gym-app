using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Account.Queries.GetMySessions;

[RequiresFeature(FeatureRegistry.Keys.Sessions)]
public sealed record GetMySessionsQuery : IQuery<IReadOnlyList<SessionResponse>>;

public sealed record SessionResponse(
    Guid SessionId,
    string? IpAddress,
    string? UserAgent,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    bool IsCurrentSession);
