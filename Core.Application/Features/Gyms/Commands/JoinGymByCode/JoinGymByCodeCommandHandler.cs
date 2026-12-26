using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Commands.JoinGymByCode;

public sealed class JoinGymByCodeCommandHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService) : IRequestHandler<JoinGymByCodeCommand, Result<Guid>>
{
    private static readonly Error InvalidCode = Error.NotFound("Gym.InvalidJoinCode", "This join code is not valid.");

    public async Task<Result<Guid>> Handle(JoinGymByCodeCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<Guid>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // A key or a support session is not a person joining a gym.
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<Guid>.Failure(Error.Forbidden("Gym.JoinNotAllowed", "This credential cannot join a gym."));

        var settings = await gymRepository.GetByJoinCodeAsync(JoinCodes.Normalize(request.Code), cancellationToken);
        if (settings is null || !settings.JoinCodeActive)
            return Result<Guid>.Failure(InvalidCode);

        var workspace = await workspaceRepository.GetByIdAsync(settings.WorkspaceId, cancellationToken);
        if (workspace is null || !workspace.IsUsable || !workspace.IsGym)
            return Result<Guid>.Failure(InvalidCode);

        var existing = await workspaceMembershipRepository.GetAsync(caller.UserId, workspace.Id, cancellationToken);
        if (existing is not null)
            return Result<Guid>.Failure(Error.Conflict("Gym.AlreadyMember", "You already have a membership in this gym."));

        var membership = new WorkspaceMembership
        {
            Id = Guid.NewGuid(),
            UserId = caller.UserId,
            WorkspaceId = workspace.Id,
            RoleId = GymDefaults.JoinRoleId,
            IsActive = true,
            JoinedAt = DateTimeOffset.UtcNow,
        };
        workspaceMembershipRepository.Add(membership);

        // A child row carries the same WorkspaceId as its parent.
        gymRepository.Add(new MemberProfile { WorkspaceMembershipId = membership.Id, WorkspaceId = workspace.Id });

        await workspaceMembershipRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Gym",
            entityId: workspace.Id,
            action: "Joined",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result<Guid>.Success(workspace.Id);
    }
}
