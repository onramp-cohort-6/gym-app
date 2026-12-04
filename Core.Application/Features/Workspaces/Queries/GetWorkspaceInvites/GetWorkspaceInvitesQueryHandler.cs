using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceInvites;

public sealed class GetWorkspaceInvitesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceInviteRepository workspaceInviteRepository,
    IUserRepository userRepository) : IRequestHandler<GetWorkspaceInvitesQuery, Result<PagedResponse<WorkspaceInviteSummaryResponse>>>
{
    public async Task<Result<PagedResponse<WorkspaceInviteSummaryResponse>>> Handle(GetWorkspaceInvitesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<PagedResponse<WorkspaceInviteSummaryResponse>>.Failure(callerResult.Error);

        if (!await WorkspaceAdminGuard.IsAdminAsync(callerResult.Value!, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
            return Result<PagedResponse<WorkspaceInviteSummaryResponse>>.Failure(
                Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its invites."));
        }

        var page = PageRequest.From(request.Page, request.PageSize);
        var (invites, totalCount) = await workspaceInviteRepository.ListOpenPagedByWorkspaceAsync(request.WorkspaceId, page, cancellationToken);

        var inviterIds = invites.Select(i => i.InvitedByUserId).Distinct().ToList();
        var inviters = inviterIds.Count == 0
            ? new Dictionary<Guid, string?>()
            : (await userRepository.GetByIdsAsync(inviterIds, cancellationToken))
                .ToDictionary(u => u.Id, u => (string?)(
                    $"{u.FirstName} {u.LastName}".Trim() is { Length: > 0 } full ? full : u.Email));

        var now = DateTimeOffset.UtcNow;
        var items = invites
            .Select(i => new WorkspaceInviteSummaryResponse(
                i.Id, i.Email, i.RoleId, i.Role.Name,
                i.InvitedByUserId, inviters.GetValueOrDefault(i.InvitedByUserId),
                i.CreatedAt, i.UpdatedAt ?? i.CreatedAt, i.ExpiresAt,
                i.ExpiresAt < now ? "Expired" : "Pending"))
            .ToList();

        return Result<PagedResponse<WorkspaceInviteSummaryResponse>>.Success(PagedResponse<WorkspaceInviteSummaryResponse>.Create(items, page, totalCount));
    }
}
