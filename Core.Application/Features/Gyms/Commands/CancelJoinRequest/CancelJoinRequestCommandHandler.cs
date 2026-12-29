using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Gyms.Commands.CancelJoinRequest;

public sealed class CancelJoinRequestCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceMembershipRepository memberships,
    IActivityLogService activityLog) : IRequestHandler<CancelJoinRequestCommand, Result>
{
    public async Task<Result> Handle(CancelJoinRequestCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await JoinRequestCaller.GetAsync(callerContextService, cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var userId = callerResult.Value!.UserId;

        // Another person's id is the same answer as an unknown one.
        var gymId = await memberships.GetWorkspaceIdOfOwnAsync(request.Id, userId, cancellationToken);
        if (gymId is null)
            return Result.Failure(Error.NotFound("JoinRequest.NotFound", "Join request not found."));

        // One conditional update: an approve or reject that got there first leaves nothing to change.
        if (await memberships.CancelPendingAsync(request.Id, userId, DateTimeOffset.UtcNow, cancellationToken) == 0)
            return Result.Failure(Error.Conflict("JoinRequest.NotPending", "This join request is no longer waiting."));

        await activityLog.LogAsync(
            userId: userId, workspaceId: gymId, entityType: "Gym", entityId: gymId.Value,
            action: "JoinCancelled", metadata: null, cancellationToken: cancellationToken);
        return Result.Success();
    }
}
