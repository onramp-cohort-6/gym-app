using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.LeaveGym;

public sealed class LeaveGymCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    ISessionRepository sessions,
    IActivityLogService activityLog,
    IGymGroupEviction gymGroupEviction,
    ILogger<LeaveGymCommandHandler> logger) : IRequestHandler<LeaveGymCommand, Result<LeaveGymDto>>
{
    public async Task<Result<LeaveGymDto>> Handle(LeaveGymCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<LeaveGymDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Only a person's own membership counts: a support session or an API key has none here, and a Personal workspace is no gym.
        var notAMember = Error.NotFound("Workspace.NotAMember", "You are not a member of this gym.");
        if (caller.IsSupportSession || caller.IsApiKey)
            return Result<LeaveGymDto>.Failure(notAMember);
        var own = await memberships.GetAsync(caller.UserId, caller.WorkspaceId, cancellationToken);
        if (own is null || own.Status != Core.Domain.Identity.MembershipStatus.Active)
            return Result<LeaveGymDto>.Failure(notAMember);
        if (!own.Workspace.IsGym)
            return Result<LeaveGymDto>.Failure(Error.NotFound("Gym.NotFound", "This workspace is not a gym."));

        var ended = await GymDeparture.EndAsync(
            caller.WorkspaceId, caller.UserId, caller.UserId, request.HideMyContent, sessions, memberships, cancellationToken);
        if (!ended.IsSuccess)
            return Result<LeaveGymDto>.Failure(ended.Error.Code == "Member.NotActive" ? notAMember : ended.Error);

        // After the save, and never able to undo it: each side effect is guarded on its own and none follows the request's token.
        // The audit row is written first; its pair also sends the member.left webhook.
        try
        {
            await activityLog.LogAsync(
                userId: caller.UserId, workspaceId: caller.WorkspaceId, entityType: "WorkspaceMembership", entityId: own.Id,
                action: "Left", metadata: $"{{\"hideContent\":{(request.HideMyContent ? "true" : "false")}}}", cancellationToken: CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A member left but the activity log failed. WorkspaceId={WorkspaceId} UserId={UserId}", caller.WorkspaceId, caller.UserId);
        }

        try
        {
            await gymGroupEviction.EvictAsync(caller.UserId, caller.WorkspaceId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A member left but stayed in the live gym group. WorkspaceId={WorkspaceId} UserId={UserId}", caller.WorkspaceId, caller.UserId);
        }

        return Result<LeaveGymDto>.Success(new LeaveGymDto(ended.Value, request.HideMyContent));
    }
}
