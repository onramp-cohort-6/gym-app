using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Roles.Queries.GetRoles;

public sealed class GetRolesQueryHandler(
    ICallerContextService callerContextService,
    IRoleRepository roleRepository) : IRequestHandler<GetRolesQuery, Result<List<RoleResponse>>>
{
    public async Task<Result<List<RoleResponse>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<RoleResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // The platform admin sees every role (one query, no workspace-id round trip). A3 (Decision 4): everyone else
        // gets global templates + custom roles of the caller's session workspace — no subtree, no other workspaces
        // the caller also belongs to.
        var roles = caller.IsPlatformAdmin
            ? await roleRepository.GetAllAsync(cancellationToken)
            : await roleRepository.GetVisibleAsync([caller.WorkspaceId], cancellationToken);

        var result = roles
            .Select(r => new RoleResponse(r.Id, r.Name, r.Description, r.Level, r.WorkspaceId))
            .ToList();

        return Result<List<RoleResponse>>.Success(result);
    }
}
