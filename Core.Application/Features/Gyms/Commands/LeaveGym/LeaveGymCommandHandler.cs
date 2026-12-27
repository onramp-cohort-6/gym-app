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

        // After the save, and never able to undo it: a failing side effect is only logged.
        try
        {
            await gymGroupEviction.EvictAsync(caller.UserId, caller.WorkspaceId, cancellationToken);
            await activityLog.LogAsync(
                userId: caller.UserId, workspaceId: caller.WorkspaceId, entityType: "Gym", entityId: caller.WorkspaceId,
                action: "MemberLeft", metadata: $"{{\"hideContent\":{(request.HideMyContent ? "true" : "false")}}}", cancellationToken: cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Side effects of leaving a gym failed after the save. WorkspaceId={WorkspaceId} UserId={UserId}", caller.WorkspaceId, caller.UserId);
        }

        return Result<LeaveGymDto>.Success(new LeaveGymDto(ended.Value, request.HideMyContent));
    }
}
