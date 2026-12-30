using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;
using Core.Domain.Comeback;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Moderation;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class GymDashboardRepository(
    CoreDbContext dbContext,
    ILogger<GymDashboardRepository> logger) : IGymDashboardRepository
{
    public async Task<GymDashboardCounts> GetCountsAsync(
        Guid workspaceId, DateOnly today, DateTimeOffset dayStartUtc, DateTimeOffset dayEndUtc, bool includeComeback,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Memberships are not tenant filtered, so the WorkspaceId here is what keeps other gyms out.
            var members = await dbContext.WorkspaceMemberships.CountAsync(
                m => m.WorkspaceId == workspaceId && m.RoleId == GymRoles.MemberId
                    && m.Status == MembershipStatus.Active && m.IsActive && m.LeftAt == null && !m.User.IsDeleted,
                cancellationToken);

            var checkIns = await dbContext.CheckIns.CountAsync(
                c => c.WorkspaceId == workspaceId && c.Status == CheckInStatus.Accepted && c.LocalDate == today,
                cancellationToken);

            var bookings = await dbContext.Bookings.CountAsync(
                b => b.WorkspaceId == workspaceId && BookingStatusRules.HoldsPlace.Contains(b.Status)
                    && dbContext.Sessions.Any(s => s.Id == b.SessionId && s.WorkspaceId == workspaceId
                        && s.Status != SessionStatus.Cancelled && s.StartsAt >= dayStartUtc && s.StartsAt < dayEndUtc),
                cancellationToken);

            var openReports = await dbContext.ReportCases.CountAsync(
                r => r.WorkspaceId == workspaceId && (r.Status == ReportCaseStatus.Open || r.Status == ReportCaseStatus.InReview),
                cancellationToken);

            int returned = 0, tracking = 0;
            if (includeComeback)
            {
                // Only approved cases are results: a case that returned while still waiting for approval has no ApprovedAt.
                var approved = dbContext.ComebackCases.Where(c => c.WorkspaceId == workspaceId && c.ApprovedAt != null);
                returned = await approved.CountAsync(c => c.Status == ComebackCaseStatus.Returned, cancellationToken);
                tracking = await approved.CountAsync(
                    c => c.Status == ComebackCaseStatus.Approved || c.Status == ComebackCaseStatus.Sent
                        || c.Status == ComebackCaseStatus.Tracking,
                    cancellationToken);
            }

            return new GymDashboardCounts(members, checkIns, bookings, openReports, returned, tracking);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(GymDashboardRepository), nameof(GetCountsAsync), workspaceId);
            throw;
        }
    }
}
