using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;

public sealed class GetWorkspaceMembersQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetWorkspaceMembersQuery, Result<PagedResponse<WorkspaceMemberResponse>>>
{
    public async Task<Result<PagedResponse<WorkspaceMemberResponse>>> Handle(GetWorkspaceMembersQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<WorkspaceMemberResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
            return Result<PagedResponse<WorkspaceMemberResponse>>.Failure(
                Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its members."));
        }

        var page = PageRequest.From(request.Page, request.PageSize);
        var (members, totalCount) = await workspaceMembershipRepository.ListPagedByWorkspaceIdAsync(
            request.WorkspaceId, PageRequest.NormalizeSearch(request.Search), page, cancellationToken);

        var items = members
            .Select(m => new WorkspaceMemberResponse(
                m.UserId, m.User.Email, m.User.FirstName, m.User.LastName,
                m.RoleId, m.Role.Name, m.Role.Level, m.IsActive, m.JoinedAt))
            .ToList();

        return Result<PagedResponse<WorkspaceMemberResponse>>.Success(PagedResponse<WorkspaceMemberResponse>.Create(items, page, totalCount));
    }
}
