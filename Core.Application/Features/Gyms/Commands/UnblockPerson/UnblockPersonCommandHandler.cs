using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Gyms.Commands.UnblockPerson;

public sealed class UnblockPersonCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IWorkspaceMembershipRepository memberships,
    IGymBlockRepository blocks,
    IActivityLogService activityLog) : IRequestHandler<UnblockPersonCommand, Result>
{
    public async Task<Result> Handle(UnblockPersonCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await GymBlockCaller.GetAsync(callerContextService, workspaces, cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await blocks.IsBlockedAsync(caller.WorkspaceId, request.UserId, cancellationToken))
            return Result.Success();

        // The row can be gone (removed by a starter workspace route); then there is no role to compare.
        var target = await memberships.GetAsync(request.UserId, caller.WorkspaceId, cancellationToken);
        if (target is not null && !GymRank.MayActOn(caller, target.Role.Level))
            return Result.Failure(GymBlockCaller.NotAllowed);

        if (await blocks.RemoveAsync(caller.WorkspaceId, request.UserId, cancellationToken) > 0)
        {
            await activityLog.LogAsync(
                userId: caller.UserId, workspaceId: caller.WorkspaceId, entityType: "Gym", entityId: caller.WorkspaceId,
                action: "PersonUnblocked", metadata: $"{{\"memberId\":\"{request.UserId}\"}}", cancellationToken: cancellationToken);
        }

        return Result.Success();
    }
}
