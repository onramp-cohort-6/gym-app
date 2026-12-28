using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaces;

public sealed class GetWorkspacesQueryHandler(
    IWorkspaceRepository workspaceRepository,
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetWorkspacesQuery, Result<PagedResponse<WorkspaceResponse>>>
{
    public async Task<Result<PagedResponse<WorkspaceResponse>>> Handle(GetWorkspacesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<WorkspaceResponse>>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var page = PageRequest.From(request.Page, request.PageSize);
        var search = PageRequest.NormalizeSearch(request.Search);

        List<Core.Domain.Identity.Workspace> workspaces;
        int totalCount;
        if (caller.IsPlatformAdmin)
        {
            (workspaces, totalCount) = await workspaceRepository.GetPagedAsync(null, search, page, cancellationToken);
        }
        else
        {
            // A3 (architect decision 2): everyone else gets the workspaces they hold an
            // active membership in — not a 403; the Users page uses this for its filter.
            var memberships = await workspaceMembershipRepository.ListMyWorkspacesAsync(caller.UserId, cancellationToken: cancellationToken);
            var ownWorkspaceIds = memberships.Select(m => m.WorkspaceId).Distinct().ToList();
            (workspaces, totalCount) = await workspaceRepository.GetPagedAsync(ownWorkspaceIds, search, page, cancellationToken);
        }

        // Admins of the workspaces on this page only.
        var admins = await workspaceMembershipRepository.GetAdminsByWorkspaceIdsAsync(workspaces.Select(t => t.Id).ToList(), cancellationToken);
        var adminsByWorkspace = admins
            .GroupBy(m => m.WorkspaceId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(m => new WorkspaceAdminSummary(m.UserId, m.User.Email, m.User.FirstName, m.User.LastName)).ToList());

        var items = workspaces
            .Select(t => new WorkspaceResponse(
                t.Id, t.Name, t.IsActive,
                adminsByWorkspace.TryGetValue(t.Id, out var list) ? list : [],
                t.IsSuspended, t.SuspendedAt, t.SuspensionReason,
                t.DisplayName, t.LogoUrl, t.TimeZone, t.Currency))
            .ToList();

        return Result<PagedResponse<WorkspaceResponse>>.Success(PagedResponse<WorkspaceResponse>.Create(items, page, totalCount));
    }
}
