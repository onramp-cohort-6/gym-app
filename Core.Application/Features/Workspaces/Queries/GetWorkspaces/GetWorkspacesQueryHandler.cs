using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaces;

public sealed class GetWorkspacesQueryHandler(
    IWorkspaceRepository workspaceRepository,
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetWorkspacesQuery, Result<List<WorkspaceResponse>>>
{
    public async Task<Result<List<WorkspaceResponse>>> Handle(GetWorkspacesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<WorkspaceResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        List<Guid> visibleWorkspaceIds;
        List<Core.Domain.Identity.Workspace> workspaces;
        if (caller.IsPlatformAdmin)
        {
            // One capped query; the rows are already the list, no second fetch by id.
            workspaces = await workspaceRepository.GetAllAsync(cancellationToken);
            visibleWorkspaceIds = workspaces.Select(t => t.Id).ToList();
        }
        else
        {
            // A3 (architect decision 2): everyone else gets the workspaces they hold an
            // active membership in — not a 403; the Users page uses this for its filter.
            var memberships = await workspaceMembershipRepository.GetByUserIdAsync(caller.UserId, cancellationToken);
            visibleWorkspaceIds = memberships.Select(m => m.WorkspaceId).ToList();
            workspaces = await workspaceRepository.GetByIdsAsync(visibleWorkspaceIds, cancellationToken);
        }

        var admins = await workspaceMembershipRepository.GetAdminsByWorkspaceIdsAsync(visibleWorkspaceIds, cancellationToken);
        var adminsByWorkspace = admins
            .GroupBy(m => m.WorkspaceId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(m => new WorkspaceAdminSummary(m.UserId, m.User.Email, m.User.FirstName, m.User.LastName)).ToList());

        var result = workspaces
            .Select(t => new WorkspaceResponse(
                t.Id, t.Name, t.IsActive,
                adminsByWorkspace.TryGetValue(t.Id, out var list) ? list : [],
                t.IsSuspended, t.SuspendedAt, t.SuspensionReason,
                t.DisplayName, t.LogoUrl, t.TimeZone, t.Currency))
            .OrderBy(t => t.Name)
            .ToList();

        return Result<List<WorkspaceResponse>>.Success(result);
    }
}
