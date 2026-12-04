using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Roles.Queries.GetRoles;

public sealed class GetRolesQueryHandler(
    ICallerContextService callerContextService,
    IRoleRepository roleRepository) : IRequestHandler<GetRolesQuery, Result<PagedResponse<RoleResponse>>>
{
    public async Task<Result<PagedResponse<RoleResponse>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<RoleResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var page = PageRequest.From(request.Page, request.PageSize);

        // The platform admin sees every role (one query, no workspace-id round trip). A3 (Decision 4): everyone else
        // gets global templates + custom roles of the caller's session workspace — no subtree, no other workspaces
        // the caller also belongs to.
        var (roles, totalCount) = await roleRepository.GetPagedAsync(
            caller.IsPlatformAdmin ? null : [caller.WorkspaceId],
            PageRequest.NormalizeSearch(request.Search), page, cancellationToken);

        var items = roles
            .Select(r => new RoleResponse(r.Id, r.Name, r.Description, r.Level, r.WorkspaceId))
            .ToList();

        return Result<PagedResponse<RoleResponse>>.Success(PagedResponse<RoleResponse>.Create(items, page, totalCount));
    }
}
