using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms.Queries.GetStaffShortcuts;

public sealed class GetStaffShortcutsQueryHandler(
    ICallerContextService callerContextService,
    IWorkspaceRepository workspaceRepository,
    IGymTimeZoneProvider gymTimeZoneProvider,
    IStaffShortcutsRepository shortcutsRepository) : IRequestHandler<GetStaffShortcutsQuery, Result<StaffShortcutsDto>>
{
    public async Task<Result<StaffShortcutsDto>> Handle(GetStaffShortcutsQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<StaffShortcutsDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var workspace = await workspaceRepository.GetByIdAsync(caller.WorkspaceId, cancellationToken);
        if (workspace is null)
            return Result<StaffShortcutsDto>.Failure(Error.NotFound("Workspace.NotFound", "Gym not found."));
        if (!workspace.IsGym)
            return Result<StaffShortcutsDto>.Failure(Error.Forbidden("Gym.NotAGym", "This workspace is not a gym."));

        var wanted = new StaffShortcutWanted(
            Bookings: caller.PermissionNames.Contains(PermissionCatalog.Names.BookingsManage),
            Reservations: caller.PermissionNames.Contains(PermissionCatalog.Names.ShopFulfil),
            CheckIns: caller.PermissionNames.Contains(PermissionCatalog.Names.CheckInManage),
            JoinRequests: caller.PermissionNames.Contains(PermissionCatalog.Names.CheckInManage));
        if (!wanted.Bookings && !wanted.Reservations && !wanted.CheckIns)
            return Result<StaffShortcutsDto>.Failure(Error.Forbidden("Staff.NoShortcuts", "You have no staff shortcuts in this gym."));

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.MinValue;
        if (wanted.CheckIns)
        {
            var zone = await gymTimeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
            if (!zone.IsSuccess)
                return Result<StaffShortcutsDto>.Failure(zone.Error);
            today = GymTime.Today(now, zone.Value!);
        }

        var counts = await shortcutsRepository.GetCountsAsync(caller.WorkspaceId, wanted, today, now, cancellationToken);
        return Result<StaffShortcutsDto>.Success(new StaffShortcutsDto(
            counts.PendingBookings, counts.OpenReservations, counts.TodaysCheckIns, counts.PendingJoinRequests));
    }
}
