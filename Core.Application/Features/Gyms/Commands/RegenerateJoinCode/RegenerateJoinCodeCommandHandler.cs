using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms.Commands.RegenerateJoinCode;

public sealed class RegenerateJoinCodeCommandHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService) : IRequestHandler<RegenerateJoinCodeCommand, Result<JoinCodeDto>>
{
    public async Task<Result<JoinCodeDto>> Handle(RegenerateJoinCodeCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<JoinCodeDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<JoinCodeDto>.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this gym to change its join code."));

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<JoinCodeDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));

        // Daily rules use the gym-local date, so a gym cannot exist without a time zone.
        if (string.IsNullOrWhiteSpace(workspace.TimeZone))
            return Result<JoinCodeDto>.Failure(Error.Validation("Gym.TimeZoneRequired", "Set the gym time zone before it can accept members."));

        var code = await JoinCodes.GenerateUniqueAsync(gymRepository, cancellationToken);
        if (code is null)
            return Result<JoinCodeDto>.Failure(Error.Failure("Gym.JoinCodeUnavailable", "Could not generate a join code. Try again."));

        var settings = await gymRepository.GetSettingsAsync(workspace.Id, cancellationToken);
        if (settings is null)
        {
            settings = new GymSettings { WorkspaceId = workspace.Id, JoinCode = code, CheckInQrToken = JoinCodes.GenerateQrToken() };
            gymRepository.Add(settings);
        }
        else
        {
            settings.JoinCode = code;
        }

        await gymRepository.SaveChangesAsync(cancellationToken);

        // The code itself is never written to the activity log.
        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Gym",
            entityId: workspace.Id,
            action: "JoinCodeRegenerated",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result<JoinCodeDto>.Success(new JoinCodeDto(settings.JoinCode, settings.JoinCodeActive));
    }
}
