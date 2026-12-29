using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Commands.JoinGymByCode;

public sealed class JoinGymByCodeCommandHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IGymBlockRepository blocks,
    IActivityLogService activityLogService,
    IUserRepository users,
    IGymNotifier notifier,
    ILogger<JoinGymByCodeCommandHandler> logger) : IRequestHandler<JoinGymByCodeCommand, Result<JoinGymResult>>
{
    private static readonly Error AlreadyMember = Error.Conflict("Gym.AlreadyMember", "You already have a membership in this gym.");
    private static readonly Error InvalidCode = Error.NotFound("Gym.InvalidJoinCode", "This join code is not valid.");

    public async Task<Result<JoinGymResult>> Handle(JoinGymByCodeCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<JoinGymResult>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // A key or a support session is not a person joining a gym.
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<JoinGymResult>.Failure(Error.Forbidden("Gym.JoinNotAllowed", "This credential cannot join a gym."));

        var target = await gymRepository.FindJoinTargetAsync(JoinCodes.Normalize(request.Code), cancellationToken);
        // A gym that switched code joining off refuses member codes too.
        if (target?.Settings is not { JoinCodeActive: true } settings)
            return Result<JoinGymResult>.Failure(InvalidCode);

        var workspace = await workspaceRepository.GetByIdAsync(settings.WorkspaceId, cancellationToken);
        if (workspace is null || !workspace.IsUsable || !workspace.IsGym)
            return Result<JoinGymResult>.Failure(InvalidCode);

        // Under the lock of this person in this gym, so a block cannot slip between its check and the new row.
        var pending = settings.JoinRequiresApproval;
        var outcome = await blocks.RunExclusiveAsync<(GymMemberStatus Status, WorkspaceMembership? Created)>(
            workspace.Id, caller.UserId, lockUserRequests: false,
            () => AddAsync(caller.UserId, workspace.Id, pending, target.ReferrerUserId, cancellationToken), cancellationToken);
        if (!outcome.IsSuccess)
            return Result<JoinGymResult>.Failure(outcome.Error);

        if (outcome.Value.Created is { } membership)
        {
            await NewGymMembership.LogAsync(activityLogService, membership, cancellationToken);
            if (membership.Status == MembershipStatus.Pending)
                await JoinRequestNotices.TellStaffAsync(gymRepository, users, notifier, logger, membership);
        }

        return Result<JoinGymResult>.Success(new JoinGymResult(workspace.Id, outcome.Value.Status));
    }

    private async Task<Result<(GymMemberStatus, WorkspaceMembership?)>> AddAsync(
        Guid userId, Guid gymId, bool pending, Guid? referredByUserId, CancellationToken cancellationToken)
    {
        static Result<(GymMemberStatus, WorkspaceMembership?)> Ok(GymMemberStatus status, WorkspaceMembership? created) =>
            Result<(GymMemberStatus, WorkspaceMembership?)>.Success((status, created));
        static Result<(GymMemberStatus, WorkspaceMembership?)> Refuse(Error error) =>
            Result<(GymMemberStatus, WorkspaceMembership?)>.Failure(error);

        // One Pending or Active membership per person per gym. A Rejected or Left person asks again with a NEW row, so
        // the old rows stay as history (ER v4.2).
        var existing = await workspaceMembershipRepository.GetAsync(userId, gymId, cancellationToken);
        if (existing is { Status: MembershipStatus.Active })
            return Refuse(AlreadyMember);

        // Someone already waiting who joins again gets the same answer as the first time: nothing is written (no new row,
        // no new log entry, JoinedAt unchanged), so nobody gains or loses a place in the queue. This holds even if the gym
        // has turned approval off since: they stay Pending until staff decide.
        if (existing is { Status: MembershipStatus.Pending })
            return Ok(GymMemberStatus.Pending, null);

        // A blocked person gets the answer of a wrong code.
        if (await blocks.IsBlockedAsync(gymId, userId, cancellationToken))
            return Refuse(InvalidCode);

        var (membership, created) = await NewGymMembership.CreateAsync(
            workspaceMembershipRepository, gymRepository, userId, gymId, pending, JoinSource.Code, referredByUserId, cancellationToken);

        // Only a path without this lock (a staff add, an invite) can have won here. If it left a waiting request, this
        // one is "waiting" too; else 409.
        if (!created)
            return membership is { Status: MembershipStatus.Pending } ? Ok(GymMemberStatus.Pending, null) : Refuse(AlreadyMember);

        return Ok(pending ? GymMemberStatus.Pending : GymMemberStatus.Active, membership);
    }
}
