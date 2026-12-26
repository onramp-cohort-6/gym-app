using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Workspaces.Commands.RemoveWorkspaceMember;

public sealed class RemoveWorkspaceMemberCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService,
    IGymGroupEviction gymGroupEviction,
    ILogger<RemoveWorkspaceMemberCommandHandler> logger) : IRequestHandler<RemoveWorkspaceMemberCommand, Result>
{
    public async Task<Result> Handle(RemoveWorkspaceMemberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, request.WorkspaceId, workspaceMembershipRepository, cancellationToken))
        {
                return Result.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this workspace to remove members."));
            }

        if (request.UserId == caller.UserId)
        {
            return Result.Failure(Error.Validation("Workspace.CannotRemoveSelf", "Use \"leave workspace\" to remove yourself."));
        }

        var members = await workspaceMembershipRepository.GetByWorkspaceIdAsync(request.WorkspaceId, cancellationToken);
        var target = members.FirstOrDefault(m => m.UserId == request.UserId);
        if (target is null)
            return Result.Failure(Error.NotFound("Workspace.MemberNotFound", "That person is not a member of this workspace."));

        var otherActiveAdmins = members.Count(m => m.UserId != request.UserId && m.IsActive && m.Role.Level <= 1);
        if (target.IsActive && target.Role.Level <= 1 && otherActiveAdmins == 0)
        {
            return Result.Failure(Error.Conflict(
                "Workspace.SoleAdmin",
                "This is the workspace's only admin — promote someone else first."));
        }

        var targetOtherMemberships = await workspaceMembershipRepository.GetByUserIdAsync(request.UserId, cancellationToken);
        var fallback = targetOtherMemberships.FirstOrDefault(m => m.WorkspaceId != request.WorkspaceId);
        if (target.User.LastWorkspaceId == request.WorkspaceId)
        {
            if (fallback is null)
            {
                return Result.Failure(Error.Conflict(
                    "Workspace.WouldOrphanMember",
                    "This person has no other workspace — add them to one first."));
            }

            target.User.LastWorkspaceId = fallback.WorkspaceId;
        }

        workspaceMembershipRepository.Remove(target);
        await workspaceMembershipRepository.SaveChangesAsync(cancellationToken);
        await gymGroupEviction.EvictAsync(request.UserId, request.WorkspaceId, cancellationToken);

        logger.LogInformation(
            "Workspace member removed — WorkspaceId={WorkspaceId} UserId={UserId} By={By}",
            request.WorkspaceId, request.UserId, caller.UserId);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: request.WorkspaceId,
            entityType: "WorkspaceMembership",
            entityId: target.Id,
            action: "Removed",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
