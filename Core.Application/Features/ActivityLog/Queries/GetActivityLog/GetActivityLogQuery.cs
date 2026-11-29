using Core.Application.Common.Features;
using MediatR;
using Core.Application.Common;

namespace Core.Application.Features.ActivityLog.Queries.GetActivityLog;

[RequiresFeature(FeatureRegistry.Keys.ActivityLog)]
public sealed record GetActivityLogQuery(
    Guid? UserId,
    Guid? WorkspaceId,
    string? EntityType,
    Guid? EntityId,
    string? Action,
    DateTimeOffset? From,
    DateTimeOffset? To,
    int Page = 1,
    int PageSize = 50) : IRequest<Result<PagedActivityLogResponse>>;
