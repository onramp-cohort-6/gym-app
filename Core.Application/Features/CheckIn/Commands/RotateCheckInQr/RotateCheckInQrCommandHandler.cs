using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.Gyms;

namespace Core.Application.Features.CheckIn.Commands.RotateCheckInQr;

public sealed class RotateCheckInQrCommandHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IActivityLogService activityLogService) : IRequestHandler<RotateCheckInQrCommand, Result<CheckInQrDto>>
{
    public async Task<Result<CheckInQrDto>> Handle(RotateCheckInQrCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CheckInQrDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken);
        if (settings is null)
            return Result<CheckInQrDto>.Failure(Error.NotFound("Gym.SettingsNotFound", "This gym has no settings yet."));

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<CheckInQrDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));

        settings.CheckInQrToken = JoinCodes.GenerateQrToken();
        await gymRepository.SaveChangesAsync(cancellationToken);

        // The token itself is never written to the activity log.
        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: workspace.Id,
            entityType: "Gym",
            entityId: workspace.Id,
            action: "CheckInQrRotated",
            metadata: null,
            cancellationToken: cancellationToken);

        return Result<CheckInQrDto>.Success(new CheckInQrDto(settings.CheckInQrToken, workspace.DisplayName ?? workspace.Name));
    }
}
