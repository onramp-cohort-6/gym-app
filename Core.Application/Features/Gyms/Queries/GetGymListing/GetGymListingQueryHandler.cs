using MediatR;
using Core.Application.Common;
using Core.Application.Common.Authorization;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms.Queries.GetGymListing;

public sealed class GetGymListingQueryHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    IWorkspaceRepository workspaceRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository) : IRequestHandler<GetGymListingQuery, Result<GymListingDto>>
{
    public async Task<Result<GymListingDto>> Handle(GetGymListingQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GymListingDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<GymListingDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));

        var guard = await GymAdminGuard.CheckAsync(caller, workspace, workspaceMembershipRepository, cancellationToken);
        if (!guard.IsSuccess)
            return Result<GymListingDto>.Failure(guard.Error);

        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken) ?? new GymSettings();
        var hours = await gymRepository.GetOpeningHoursAsync(caller.WorkspaceId, cancellationToken);
        var amenities = await gymRepository.GetAmenityCodesAsync(caller.WorkspaceId, cancellationToken);
        return Result<GymListingDto>.Success(GymListingMapping.ToDto(workspace, settings, hours, amenities));
    }
}
