using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceInvites;

public sealed class GetWorkspaceInvitesQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceInviteRepository workspaceInviteRepository,
    IUserRepository userRepository) : IRequestHandler<GetWorkspaceInvitesQuery, Result<List<WorkspaceInviteSummaryResponse>>>
{
    public async Task<Result<List<WorkspaceInviteSummaryResponse>>> Handle(GetWorkspaceInvitesQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<List<WorkspaceInviteSummaryResponse>>.Failure(callerResult.Error);

        if (!await WorkspaceAdminGuard.IsAdminAsync(callerResult.Value!, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
            return Result<List<WorkspaceInviteSummaryResponse>>.Failure(
                Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to view its invites."));
        }

        var invites = await workspaceInviteRepository.ListOpenByWorkspaceAsync(request.WorkspaceId, cancellationToken);

        var inviterIds = invites.Select(i => i.InvitedByUserId).Distinct().ToList();
        var inviters = inviterIds.Count == 0
            ? new Dictionary<Guid, string?>()
            : (await userRepository.GetByIdsAsync(inviterIds, cancellationToken))
                .ToDictionary(u => u.Id, u => (string?)(
                    $"{u.FirstName} {u.LastName}".Trim() is { Length: > 0 } full ? full : u.Email));

        var now = DateTimeOffset.UtcNow;
        var response = invites
            .Select(i => new WorkspaceInviteSummaryResponse(
                i.Id, i.Email, i.RoleId, i.Role.Name,
                i.InvitedByUserId, inviters.GetValueOrDefault(i.InvitedByUserId),
                i.CreatedAt, i.UpdatedAt ?? i.CreatedAt, i.ExpiresAt,
                i.ExpiresAt < now ? "Expired" : "Pending"))
            .ToList();

        return Result<List<WorkspaceInviteSummaryResponse>>.Success(response);
    }
}
