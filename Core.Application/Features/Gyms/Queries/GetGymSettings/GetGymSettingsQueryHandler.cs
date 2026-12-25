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
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetGymSettingsQuery, Result<GymSettingsDto>>
{
    public async Task<Result<GymSettingsDto>> Handle(GetGymSettingsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GymSettingsDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!await WorkspaceAdminGuard.IsAdminAsync(caller, caller.WorkspaceId, workspaceMembershipRepository, cancellationToken))
            return Result<GymSettingsDto>.Failure(Error.Forbidden("Workspace.NotAdmin", "You must be an admin of this gym to see its settings."));

        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken) ?? new GymSettings();
        return Result<GymSettingsDto>.Success(GymSettingsMapping.ToDto(settings));
    }
}
