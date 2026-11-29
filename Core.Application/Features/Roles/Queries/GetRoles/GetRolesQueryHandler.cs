using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Roles.Queries.GetRoles;

public sealed class GetRolesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IRoleRepository roleRepository) : IRequestHandler<GetRolesQuery, Result<List<RoleResponse>>>
{
    public async Task<Result<List<RoleResponse>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<RoleResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        List<Guid> visibleWorkspaceIds;
        if (caller.IsPlatformAdmin)
        {
            visibleWorkspaceIds = (await workspaceRepository.GetAllAsync(cancellationToken))
                .Select(t => t.Id)
                .ToList();
        }
        else
        {
            // A3 (Decision 4): global templates + custom roles of the caller's session
            // workspace — no subtree, no other workspaces the caller also belongs to.
            visibleWorkspaceIds = [caller.WorkspaceId];
        }

        var roles = await roleRepository.GetVisibleAsync(visibleWorkspaceIds, cancellationToken);

        var result = roles
            .Select(r => new RoleResponse(r.Id, r.Name, r.Description, r.Level, r.WorkspaceId))
            .ToList();

        return Result<List<RoleResponse>>.Success(result);
    }
}
