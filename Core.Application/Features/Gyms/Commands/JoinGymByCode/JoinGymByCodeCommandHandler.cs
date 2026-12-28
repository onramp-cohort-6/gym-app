using MediatR;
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
    IActivityLogService activityLogService) : IRequestHandler<JoinGymByCodeCommand, Result<JoinGymResult>>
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

        // One Pending or Active membership per person per gym. A Rejected or Left person asks again with a NEW row, so
        // the old rows stay as history (ER v4.2).
        var existing = await workspaceMembershipRepository.GetAsync(caller.UserId, workspace.Id, cancellationToken);
        if (existing is { Status: MembershipStatus.Active })
            return Result<JoinGymResult>.Failure(AlreadyMember);

        // Someone already waiting who joins again gets the same answer as the first time: nothing is written (no new row,
        // no new log entry, JoinedAt unchanged), so nobody gains or loses a place in the queue. This holds even if the gym
        // has turned approval off since: they stay Pending until staff decide.
        if (existing is { Status: MembershipStatus.Pending })
            return Result<JoinGymResult>.Success(new JoinGymResult(workspace.Id, GymMemberStatus.Pending));

        var pending = settings.JoinRequiresApproval;
        var now = DateTimeOffset.UtcNow;

        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = caller.UserId,
            WorkspaceId = workspace.Id,
            RoleId = GymDefaults.JoinRoleId,
            Status = pending ? MembershipStatus.Pending : MembershipStatus.Active,
            IsActive = !pending,
            JoinedAt = now,
            ReferredByUserId = target.ReferrerUserId,
        };
        workspaceMembershipRepository.Add(membership);

        // A child row carries the same WorkspaceId as its parent.
        gymRepository.Add(new MemberProfile { WorkspaceMembershipId = membership.Id, WorkspaceId = workspace.Id });

        // Two joins at once by the same person: the partial unique index lets exactly one row in.
        if (!await workspaceMembershipRepository.TrySaveNewMembershipAsync(cancellationToken))
        {
            // The other request won. If it left a waiting request, this one is "waiting" too; if it made the person Active, 409.
            var winner = await workspaceMembershipRepository.GetAsync(caller.UserId, workspace.Id, cancellationToken);
            return winner is { Status: MembershipStatus.Pending }
                ? Result<JoinGymResult>.Success(new JoinGymResult(workspace.Id, GymMemberStatus.Pending))
                : Result<JoinGymResult>.Failure(AlreadyMember);
        }

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Gym",
            entityId: workspace.Id,
            action: "Joined",
            metadata: $"{{\"status\":\"{membership.Status}\"}}",
            cancellationToken: cancellationToken);

        return Result<JoinGymResult>.Success(new JoinGymResult(workspace.Id, pending ? GymMemberStatus.Pending : GymMemberStatus.Active));
    }
}
