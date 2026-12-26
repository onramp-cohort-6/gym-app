using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms.Commands.UpdateGymSettings;

public sealed class UpdateGymSettingsCommandHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IActivityLogService activityLogService) : IRequestHandler<UpdateGymSettingsCommand, Result<GymSettingsDto>>
{
    public async Task<Result<GymSettingsDto>> Handle(UpdateGymSettingsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GymSettingsDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<GymSettingsDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));

        var guard = await GymAdminGuard.CheckAsync(caller, workspace, workspaceMembershipRepository, cancellationToken);
        if (!guard.IsSuccess)
            return Result<GymSettingsDto>.Failure(guard.Error);

        var body = request.Settings;
        if (body.CheckInRadiusMeters is < UpdateGymSettingsCommandValidator.MinRadiusMeters or > UpdateGymSettingsCommandValidator.MaxRadiusMeters)
            return Result<GymSettingsDto>.Failure(Error.Validation("GymSettings.RadiusOutOfRange",
                $"The check-in radius must be between {UpdateGymSettingsCommandValidator.MinRadiusMeters} and {UpdateGymSettingsCommandValidator.MaxRadiusMeters} meters."));

        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken);
        if (settings is null)
        {
            var code = await JoinCodes.GenerateUniqueAsync(gymRepository, cancellationToken);
            if (code is null)
                return Result<GymSettingsDto>.Failure(Error.Failure("Gym.JoinCodeUnavailable", "Could not generate a join code. Try again."));
            settings = new GymSettings { WorkspaceId = caller.WorkspaceId, JoinCode = code, CheckInQrToken = JoinCodes.GenerateQrToken() };
            gymRepository.Add(settings);
        }

        settings.Address = Clean(body.Address);
        settings.Phone = Clean(body.Phone);
        settings.Description = Clean(body.Description);
        settings.Latitude = body.Latitude;
        settings.Longitude = body.Longitude;
        settings.CheckInRadiusMeters = body.CheckInRadiusMeters;
        settings.BookingCancelWindowHours = body.BookingCancelWindowHours;
        settings.PartnerRequestExpiryDays = body.PartnerRequestExpiryDays;
        settings.DeclineWaitDays = body.DeclineWaitDays;
        settings.JoinRequiresApproval = body.JoinRequiresApproval!.Value; // the validator refused null

        await gymRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "Gym",
            entityId: caller.WorkspaceId,
            action: "SettingsChanged",
            metadata: System.Text.Json.JsonSerializer.Serialize(new { joinRequiresApproval = settings.JoinRequiresApproval, checkInRadiusMeters = settings.CheckInRadiusMeters }),
            cancellationToken: cancellationToken);

        return Result<GymSettingsDto>.Success(GymSettingsMapping.ToDto(settings));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
