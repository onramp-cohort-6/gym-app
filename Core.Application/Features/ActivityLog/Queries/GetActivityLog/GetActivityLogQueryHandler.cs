using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.ActivityLog.Queries.GetActivityLog;

public sealed class GetActivityLogQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IActivityLogRepository activityLogRepository) : IRequestHandler<GetActivityLogQuery, Result<PagedActivityLogResponse>>
{
    public async Task<Result<PagedActivityLogResponse>> Handle(GetActivityLogQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedActivityLogResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var pageSize = request.PageSize;
        if (pageSize < 1) pageSize = 50;
        if (pageSize > 200) pageSize = 200;

        var page = request.Page;
        if (page < 1) page = 1;

        // A3 (Decision 4): non-platform callers only ever see entries of their session
        // workspace; a workspaceId filter onto any other workspace is a hard 403. Platform
        // admins keep the unfiltered view (null = no workspace filtering) plus an optional filter.
        IReadOnlyCollection<Guid>? workspaceFilter;
        if (caller.IsPlatformAdmin)
        {
            workspaceFilter = request.WorkspaceId is null ? null : [request.WorkspaceId.Value];
        }
        else
        {
            if (request.WorkspaceId is not null && request.WorkspaceId != caller.WorkspaceId)
            {
                return Result<PagedActivityLogResponse>.Failure(Error.Forbidden("Activity.OutOfScope", "Workspace is out of scope."));
            }

            workspaceFilter = [caller.WorkspaceId];
        }

        var (items, totalCount) = await activityLogRepository.SearchAsync(
            userId: request.UserId,
            workspaceIds: workspaceFilter,
            entityType: request.EntityType,
            entityId: request.EntityId,
            action: request.Action,
            from: request.From,
            to: request.To,
            page: page,
            pageSize: pageSize,
            cancellationToken: cancellationToken);

        var actorIds = items
            .Select(x => x.UserId)
            .Where(x => x is not null)
            .Select(x => x!.Value)
            .Distinct()
            .ToList();

        // ActorDisplayName is computed here from FirstName/LastName rather than read from a
        // stored column — User no longer has a redundant DisplayName field, but activity-log
        // rows still benefit from a single readable label for "who did this".
        var actorLookup = new Dictionary<Guid, (string? Email, string? DisplayName)>();
        if (actorIds.Count != 0)
        {
            var actors = await userRepository.GetByIdsAsync(actorIds, cancellationToken);
            actorLookup = actors.ToDictionary(x => x.Id, x => (x.Email, ComputeDisplayName(x.FirstName, x.LastName)));
        }

        var mapped = items
            .Select(x =>
            {
                (string? Email, string? DisplayName)? actor = null;

                if (x.UserId is not null && actorLookup.TryGetValue(x.UserId.Value, out var found))
                {
                    actor = found;
                }

                return new ActivityLogRowResponse(
                    x.Id,
                    x.UserId,
                    actor?.Email,
                    actor?.DisplayName,
                    x.WorkspaceId,
                    x.EntityType,
                    x.EntityId,
                    x.Action,
                    x.IpAddress,
                    x.UserAgent,
                    x.Metadata,
                    x.CreatedAt);
            })
            .ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        return Result<PagedActivityLogResponse>.Success(new PagedActivityLogResponse(
            mapped,
            page,
            pageSize,
            totalCount,
            totalPages));
    }

    private static string? ComputeDisplayName(string? firstName, string? lastName)
    {
        var combined = $"{firstName} {lastName}".Trim();
        return combined.Length == 0 ? null : combined;
    }
}
