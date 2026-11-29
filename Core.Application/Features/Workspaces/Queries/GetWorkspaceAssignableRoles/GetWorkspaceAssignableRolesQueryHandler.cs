using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceAssignableRoles;

public sealed class GetWorkspaceAssignableRolesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IRoleRepository roleRepository) : IRequestHandler<GetWorkspaceAssignableRolesQuery, Result<List<WorkspaceRoleResponse>>>
{
    public async Task<Result<List<WorkspaceRoleResponse>>> Handle(GetWorkspaceAssignableRolesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<WorkspaceRoleResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result<List<WorkspaceRoleResponse>>.Failure(
                    Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its assignable roles."));
            }

        var roles = await roleRepository.GetVisibleAsync([request.WorkspaceId], cancellationToken);

        var response = roles
            .Where(r => r.Level > 0) // Never offer SuperAdmin as a workspace-membership role.
            .Select(r => new WorkspaceRoleResponse(r.Id, r.Name, r.Level))
            .ToList();

        return Result<List<WorkspaceRoleResponse>>.Success(response);
    }
}
