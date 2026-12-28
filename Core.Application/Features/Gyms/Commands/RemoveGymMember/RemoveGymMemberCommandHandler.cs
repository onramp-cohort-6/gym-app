using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Notifications;

namespace Core.Application.Features.Gyms.Commands.RemoveGymMember;

public sealed class RemoveGymMemberCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    ISessionRepository sessions,
    IActivityLogService activityLog,
    IGymNotifier notifier,
    IGymGroupEviction gymGroupEviction,
    ILogger<RemoveGymMemberCommandHandler> logger) : IRequestHandler<RemoveGymMemberCommand, Result<MemberRemovedDto>>
{
    public async Task<Result<MemberRemovedDto>> Handle(RemoveGymMemberCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MemberRemovedDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // The current row of the person in the session gym only: another gym's member has no row here.
        var target = await memberships.GetAsync(request.UserId, caller.WorkspaceId, cancellationToken);
        if (target is null)
            return Result<MemberRemovedDto>.Failure(Error.NotFound("Member.NotFound", "Member not found in this gym."));
        if (!target.Workspace.IsGym)
            return Result<MemberRemovedDto>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));
        if (request.UserId == caller.UserId)
            return Result<MemberRemovedDto>.Failure(Error.Forbidden("Member.CannotRemove", "You cannot remove yourself. Leave the gym instead."));
        if (target.Status != Core.Domain.Identity.MembershipStatus.Active)
            return Result<MemberRemovedDto>.Failure(Error.Conflict("Member.NotActive", "This person is not an active member of the gym."));

        // Level 1 is Admin: an Admin may remove another Admin (the last one is protected), everybody else only people below them.
        var mayRemove = caller.IsPlatformAdmin || target.Role.Level > caller.RoleLevel || (caller.RoleLevel <= 1 && target.Role.Level <= 1);
        if (!mayRemove)
            return Result<MemberRemovedDto>.Failure(Error.Forbidden("Member.CannotRemove", "You cannot remove a person of the same or a higher role."));

        var ended = await GymDeparture.EndAsync(
            caller.WorkspaceId, request.UserId, caller.UserId, request.HideContent, sessions, memberships, cancellationToken);
        if (!ended.IsSuccess)
            return Result<MemberRemovedDto>.Failure(ended.Error);

        // After the save, and never able to undo it: the person is already removed, so each side effect is guarded on its own
        // and none of them follows the request's token. The audit row is written first; its pair also sends the member.removed webhook.
        try
        {
            await activityLog.LogAsync(
                userId: caller.UserId, workspaceId: caller.WorkspaceId, entityType: "WorkspaceMembership", entityId: target.Id,
                action: "Removed", metadata: $"{{\"memberId\":\"{request.UserId}\"}}", cancellationToken: CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A member was removed but the activity log failed. WorkspaceId={WorkspaceId} UserId={UserId}", caller.WorkspaceId, request.UserId);
        }

        try
        {
            await gymGroupEviction.EvictAsync(request.UserId, caller.WorkspaceId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A member was removed but stayed in the live gym group. WorkspaceId={WorkspaceId} UserId={UserId}", caller.WorkspaceId, request.UserId);
        }

        await notifier.TryAsync(new GymNotification(
            caller.WorkspaceId, [request.UserId], NotificationType.Info, "Removed from the gym",
            "You were removed from the gym.", "Gym", caller.WorkspaceId), logger, "Removing a member", CancellationToken.None);

        return Result<MemberRemovedDto>.Success(new MemberRemovedDto(request.UserId, GymMemberStatus.Left, ended.Value));
    }
}
