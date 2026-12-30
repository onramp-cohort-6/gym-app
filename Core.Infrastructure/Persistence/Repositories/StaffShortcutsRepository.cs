using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;
using Core.Domain.Identity;
using Core.Domain.Shop;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class StaffShortcutsRepository(
    CoreDbContext dbContext,
    ILogger<StaffShortcutsRepository> logger) : IStaffShortcutsRepository
{
    public async Task<StaffShortcutCounts> GetCountsAsync(
        Guid workspaceId, StaffShortcutWanted wanted, DateOnly today, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        try
        {
            // Each count also filters by WorkspaceId, so the numbers stay right even if a tenant filter is off.
            int? bookings = null, reservations = null, checkIns = null, joinRequests = null;

            if (wanted.Bookings)
                bookings = await dbContext.Bookings.CountAsync(
                    b => b.WorkspaceId == workspaceId && b.Status == BookingStatus.Requested
                        && dbContext.Sessions.Any(s => s.Id == b.SessionId && s.WorkspaceId == workspaceId
                            && s.Status == SessionStatus.Scheduled && s.StartsAt > now),
                    cancellationToken);

            if (wanted.Reservations)
                reservations = await dbContext.ShopReservations.CountAsync(
                    r => r.WorkspaceId == workspaceId && r.Status == ShopReservationStatus.Reserved, cancellationToken);

            if (wanted.CheckIns)
                checkIns = await dbContext.CheckIns.CountAsync(
                    c => c.WorkspaceId == workspaceId && c.Status == CheckInStatus.Accepted && c.LocalDate == today, cancellationToken);

            if (wanted.JoinRequests)
                joinRequests = await dbContext.WorkspaceMemberships.CountAsync(
                    m => m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Pending, cancellationToken);

            return new StaffShortcutCounts(bookings, reservations, checkIns, joinRequests);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(StaffShortcutsRepository), nameof(GetCountsAsync), workspaceId);
            throw;
        }
    }
}
