using Core.Application.Common.Authorization;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.LeaveWorkspace;

public sealed class LeaveWorkspaceCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService,
    IGymGroupEviction gymGroupEviction,
    ILogger<LeaveWorkspaceCommandHandler> logger) : IRequestHandler<LeaveWorkspaceCommand, Result>
{
    public async Task<Result> Handle(LeaveWorkspaceCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var myMemberships = await workspaceMembershipRepository.GetByUserIdAsync(caller.UserId, cancellationToken);
        var myMembership = myMemberships.FirstOrDefault(m => m.WorkspaceId == request.WorkspaceId);
        if (myMembership is null)
            return Result.Failure(Error.NotFound("Workspace.NotAMember", "You are not a member of this workspace."));

        if (myMemberships.Count <= 1)
        {
            return Result.Failure(Error.Conflict(
                "Workspace.OnlyWorkspace",
                "You can't leave your only workspace — create or join another one first."));
        }

        var allMembers = await workspaceMembershipRepository.GetByWorkspaceIdAsync(request.WorkspaceId, cancellationToken);
        var activeMembers = allMembers.Where(m => m.IsActive).ToList();
        var otherActiveAdmins = activeMembers.Count(m => m.UserId != caller.UserId && m.Role.Level <= 1);
        var callerIsAdmin = myMembership.Role.Level <= 1;

        if (callerIsAdmin && otherActiveAdmins == 0 && activeMembers.Count > 1)
        {
            return Result.Failure(Error.Conflict(
                "Workspace.SoleAdmin",
                "You're the only admin here — promote another member to Admin before leaving."));
        }

        var myTrackedRow = CurrentMembership.Find(allMembers, caller.UserId)!;
        workspaceMembershipRepository.Remove(myTrackedRow);

        if (caller.WorkspaceId == request.WorkspaceId)
        {
            var fallback = myMemberships.First(m => m.WorkspaceId != request.WorkspaceId);
            myTrackedRow.User.LastWorkspaceId = fallback.WorkspaceId;
        }

        var remainingMembers = activeMembers.Count(m => m.UserId != caller.UserId);
        if (remainingMembers == 0)
        {
            var workspace = await workspaceRepository.GetByIdAsync(request.WorkspaceId, cancellationToken);
            if (workspace is not null)
                workspaceRepository.Remove(workspace); // Cascade-deletes the (now-orphaned) membership rows too.
        }

        await workspaceMembershipRepository.SaveChangesAsync(cancellationToken);
        await gymGroupEviction.EvictAsync(caller.UserId, request.WorkspaceId, cancellationToken);

        logger.LogInformation(
            "User left workspace — UserId={UserId} WorkspaceId={WorkspaceId} WorkspaceDeleted={WorkspaceDeleted}",
            caller.UserId, request.WorkspaceId, remainingMembers == 0);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "WorkspaceMembership",
            entityId: myTrackedRow.Id,
            action: "Left",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
