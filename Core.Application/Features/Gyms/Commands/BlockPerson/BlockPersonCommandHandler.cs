using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Commands.BlockPerson;

public sealed class BlockPersonCommandHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaces,
    IWorkspaceMembershipRepository memberships,
    IGymBlockRepository blocks,
    IActivityLogService activityLog,
    IGymNotifier notifier,
    ILogger<BlockPersonCommandHandler> logger) : IRequestHandler<BlockPersonCommand, Result>
{
    private static readonly Error ActiveMember = Error.Conflict(
        "Block.ActiveMember", "This person is an active member. Remove them before blocking.");

    public async Task<Result> Handle(BlockPersonCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await GymBlockCaller.GetAsync(callerContextService, workspaces, cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // Under the lock of this person in this gym: a request or code join either finds the block, or saved its row before
        // and the row is rejected here.
        var outcome = await blocks.RunExclusiveAsync<(bool Added, bool Rejected)>(
            caller.WorkspaceId, request.UserId, lockUserRequests: false,
            () => BlockAsync(caller, request.UserId, cancellationToken), cancellationToken);
        if (!outcome.IsSuccess)
            return Result.Failure(outcome.Error);

        // After the commit, so nobody is told about a change that was not stored. The person hears only of the rejection.
        if (outcome.Value.Added)
        {
            await activityLog.LogAsync(
                userId: caller.UserId, workspaceId: caller.WorkspaceId, entityType: "Gym", entityId: caller.WorkspaceId,
                action: "PersonBlocked", metadata: $"{{\"memberId\":\"{request.UserId}\"}}", cancellationToken: cancellationToken);
        }

        if (outcome.Value.Rejected)
        {
            await JoinDecisions.AnnounceAsync(
                activityLog, notifier, logger, caller, request.UserId, MembershipStatus.Rejected, reason: null, cancellationToken);
        }

        return Result.Success();
    }

    private async Task<Result<(bool, bool)>> BlockAsync(CallerContext caller, Guid userId, CancellationToken cancellationToken)
    {
        // Only a person this gym already knows (any status): another gym's people and unknown ids are the same 404.
        var target = await memberships.GetAsync(userId, caller.WorkspaceId, cancellationToken);
        if (target is null)
            return Result<(bool, bool)>.Failure(Error.NotFound("Member.NotFound", "Member not found in this gym."));
        if (target.Status == MembershipStatus.Active)
            return Result<(bool, bool)>.Failure(ActiveMember);
        if (!GymRank.MayActOn(caller, target.Role.Level))
            return Result<(bool, bool)>.Failure(GymBlockCaller.NotAllowed);

        var rejected = await memberships.DecideJoinAsync(
            caller.WorkspaceId, userId, MembershipStatus.Rejected, caller.UserId, DateTimeOffset.UtcNow, cancellationToken) > 0;

        // An approval that got there first leaves nothing to reject: the person is a member now.
        if (!rejected && (await memberships.GetAsync(userId, caller.WorkspaceId, cancellationToken))?.Status == MembershipStatus.Active)
            return Result<(bool, bool)>.Failure(ActiveMember);

        var added = !await blocks.IsBlockedAsync(caller.WorkspaceId, userId, cancellationToken);
        if (added)
        {
            await blocks.AddAsync(new GymBlock
            {
                WorkspaceId = caller.WorkspaceId,
                UserId = userId,
                BlockedByUserId = caller.UserId,
                BlockedAt = DateTimeOffset.UtcNow,
            }, cancellationToken);
        }

        return Result<(bool, bool)>.Success((added, rejected));
    }
}
