using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.RevokeWorkspaceInvite;

public sealed class RevokeWorkspaceInviteCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IWorkspaceInviteRepository workspaceInviteRepository,
    IActivityLogService activityLogService,
    ILogger<RevokeWorkspaceInviteCommandHandler> logger) : IRequestHandler<RevokeWorkspaceInviteCommand, Result>
{
    public async Task<Result> Handle(RevokeWorkspaceInviteCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to revoke invites."));

        var invite = await workspaceInviteRepository.GetByIdAsync(request.WorkspaceId, request.InviteId, cancellationToken);
        if (invite is null)
            return Result.Failure(Error.NotFound("Invite.NotFound", "Invite not found."));
        if (invite.AcceptedAt is not null)
            return Result.Failure(Error.Conflict("Invite.AlreadyAccepted", "That invite has already been accepted."));

        workspaceInviteRepository.Remove(invite);
        await workspaceInviteRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Workspace invite revoked — WorkspaceId={WorkspaceId} InviteId={InviteId} By={By}",
            request.WorkspaceId, invite.Id, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "WorkspaceInvite",
            entityId: invite.Id,
            action: "Revoked",
            metadata: JsonSerializer.Serialize(new { email = invite.Email }),
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
