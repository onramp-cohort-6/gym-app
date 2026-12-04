using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceAssignableRoles;

public sealed class GetWorkspaceAssignableRolesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IRoleRepository roleRepository) : IRequestHandler<GetWorkspaceAssignableRolesQuery, Result<PagedResponse<WorkspaceRoleResponse>>>
{
    public async Task<Result<PagedResponse<WorkspaceRoleResponse>>> Handle(GetWorkspaceAssignableRolesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<WorkspaceRoleResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result<PagedResponse<WorkspaceRoleResponse>>.Failure(
                    Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its assignable roles."));
            }

        var page = PageRequest.From(request.Page, request.PageSize);
        var (roles, totalCount) = await roleRepository.GetPagedAsync([request.WorkspaceId], null, page, cancellationToken);

        var response = roles
            .Where(r => r.Level > 0) // Never offer SuperAdmin as a workspace-membership role (level 0 is retired, so none exist).
            .Select(r => new WorkspaceRoleResponse(r.Id, r.Name, r.Level))
            .ToList();

        return Result<PagedResponse<WorkspaceRoleResponse>>.Success(PagedResponse<WorkspaceRoleResponse>.Create(response, page, totalCount));
    }
}
