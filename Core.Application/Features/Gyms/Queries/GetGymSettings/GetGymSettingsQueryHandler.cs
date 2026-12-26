using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms.Queries.GetGymSettings;

public sealed class GetGymSettingsQueryHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetGymSettingsQuery, Result<GymSettingsDto>>
{
    public async Task<Result<GymSettingsDto>> Handle(GetGymSettingsQuery request, CancellationToken cancellationToken)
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

        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken) ?? new GymSettings();
        return Result<GymSettingsDto>.Success(GymSettingsMapping.ToDto(settings));
    }
}
