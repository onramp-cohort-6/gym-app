using MediatR;
using Core.Application.Common;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Queries.GetGymDashboard;

public sealed class GetGymDashboardQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IGymTimeZoneProvider gymTimeZoneProvider,
    IFeatureGate featureGate,
    IGymDashboardRepository dashboardRepository) : IRequestHandler<GetGymDashboardQuery, Result<GymDashboardDto>>
{
    public async Task<Result<GymDashboardDto>> Handle(GetGymDashboardQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<GymDashboardDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<GymDashboardDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));
        if (!workspace.IsGym)
            return Result<GymDashboardDto>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));
        if (!caller.PermissionNames.Contains(PermissionCatalog.Names.DashboardAccess))
            return Result<GymDashboardDto>.Failure(Error.Forbidden("Gym.DashboardNotAllowed", "You cannot open the dashboard of this gym."));

        var zone = await gymTimeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<GymDashboardDto>.Failure(zone.Error);

        var today = GymTime.Today(DateTimeOffset.UtcNow, zone.Value!);
        var (startUtc, endUtc) = GymTime.LocalDayRangeUtc(today, zone.Value!);
        var comeback = await featureGate.IsWorkspaceEnabledAsync(FeatureRegistry.Keys.GymComeback, caller.WorkspaceId, cancellationToken);
        var counts = await dashboardRepository.GetCountsAsync(caller.WorkspaceId, today, startUtc, endUtc, comeback, cancellationToken);

        return Result<GymDashboardDto>.Success(new GymDashboardDto(
            counts.Members, counts.CheckIns, counts.Bookings, OverdueDues: 0, counts.OpenReports, counts.ComebackReturned, counts.ComebackTracking));
    }
}
