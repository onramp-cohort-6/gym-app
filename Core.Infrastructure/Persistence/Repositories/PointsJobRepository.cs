using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.CheckIns;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>
/// Reads and writes of the points jobs (M4.10-B). The jobs set the tenant scope to one gym at a time, so the global filter applies;
/// every query also names the gym. <see cref="ListGymsAsync"/> and the ledger check read across gyms on purpose.
/// </summary>
public sealed class PointsJobRepository(CoreDbContext dbContext) : IPointsJobRepository
{
    public async Task<IReadOnlyList<JobGym>> ListGymsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Workspaces.AsNoTracking()
            .Where(w => w.Kind == WorkspaceKind.Managed && w.IsActive && !w.IsSuspended && w.TimeZone != null)
            .OrderBy(w => w.Id)
            .Select(w => new JobGym(w.Id, w.TimeZone!))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StreakRow>> ListStreakRowsAsync(Guid workspaceId, DateOnly weekStart, CancellationToken cancellationToken = default) =>
        await dbContext.MemberPoints.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && (m.StreakWeekStart == null || m.StreakWeekStart < weekStart))
            .Select(m => new StreakRow(m.UserId, m.StreakWeeks, m.BestStreakWeeks, m.StreakWeekStart))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<(Guid UserId, DateOnly LocalDate)>> ListAcceptedDatesAsync(
        Guid workspaceId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.CheckIns.AsNoTracking()
            .Where(c => c.WorkspaceId == workspaceId && c.Status == CheckInStatus.Accepted && c.LocalDate >= from && c.LocalDate <= to)
            .Select(c => new { c.UserId, c.LocalDate })
            .ToListAsync(cancellationToken);
        return rows.Select(r => (r.UserId, r.LocalDate)).ToList();
    }

    public async Task<bool> TrySetStreakAsync(
        Guid workspaceId, Guid userId, DateOnly? expectedStart, int streakWeeks, int bestStreakWeeks, DateOnly weekStart, CancellationToken cancellationToken = default)
    {
        // One conditional statement: the week is counted only while nobody else counted it first. MemberPoints has no audit columns.
        var changed = await dbContext.MemberPoints
            .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.StreakWeekStart == expectedStart)
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.StreakWeeks, streakWeeks)
                .SetProperty(m => m.BestStreakWeeks, m => m.BestStreakWeeks > bestStreakWeeks ? m.BestStreakWeeks : bestStreakWeeks)
                .SetProperty(m => m.StreakWeekStart, weekStart), cancellationToken);
        return changed == 1;
    }

    public async Task<IReadOnlyList<ComebackCheckIn>> ListUnpaidComebacksAsync(
        Guid workspaceId, DateOnly fromDate, int gapDays, CancellationToken cancellationToken = default)
    {
        var accepted = dbContext.CheckIns.AsNoTracking().Where(c => c.WorkspaceId == workspaceId && c.Status == CheckInStatus.Accepted);
        var query =
            from c in accepted
            where c.LocalDate >= fromDate
            let previous = accepted.Where(p => p.UserId == c.UserId && p.LocalDate < c.LocalDate).Max(p => (DateOnly?)p.LocalDate)
            where previous != null && previous <= c.LocalDate.AddDays(-gapDays)
            where dbContext.WorkspaceMemberships.Any(m => m.WorkspaceId == workspaceId && m.UserId == c.UserId && m.Status == MembershipStatus.Active && m.IsActive)
            where !dbContext.PointTransactions.Any(t => t.WorkspaceId == workspaceId && t.SourceType == "Comeback" && t.SourceId == c.Id)
            orderby c.CheckedInAt
            select new ComebackCheckIn(c.Id, c.UserId, c.LocalDate, c.CheckedInAt);
        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<(Guid UserId, int Points)>> ListEarnedInPeriodAsync(
        Guid workspaceId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken cancellationToken = default)
    {
        var eligible = dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Active && m.IsActive && m.RoleId == GymRoles.MemberId)
            .Where(m => m.User.IsActive && !m.User.IsDeleted)
            .Where(m => !dbContext.MemberProfiles.Any(p => p.WorkspaceMembershipId == m.Id && !p.ShowOnLeaderboard))
            .Select(m => m.UserId);

        // Points earned: positive rows without shop refunds (those give back spent points).
        var rows = await dbContext.PointTransactions.AsNoTracking()
            .Where(t => t.WorkspaceId == workspaceId && t.Points > 0 && t.Reason != PointReason.ShopRefund && t.OccurredAt >= startUtc && t.OccurredAt < endUtc)
            .Join(eligible, t => t.UserId, userId => userId, (t, userId) => new { userId, t.Points })
            .GroupBy(x => x.userId)
            .Select(g => new { UserId = g.Key, Points = g.Sum(x => x.Points) })
            .Where(x => x.Points > 0)
            .ToListAsync(cancellationToken);
        return rows.Select(r => (r.UserId, r.Points)).ToList();
    }

    public Task<bool> SnapshotExistsAsync(Guid workspaceId, DateOnly periodStart, CancellationToken cancellationToken = default) =>
        dbContext.LeaderboardSnapshots.AsNoTracking()
            .AnyAsync(s => s.WorkspaceId == workspaceId && s.Period == LeaderboardPeriod.Month && s.PeriodStart == periodStart, cancellationToken);

    public async Task<bool> TryAddSnapshotAsync(LeaderboardSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        dbContext.LeaderboardSnapshots.Add(snapshot);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The unique index (gym, period, start): another run closed this month first.
            dbContext.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<(IReadOnlyList<LedgerMismatch> Rows, int Total)> ListLedgerMismatchesAsync(int take, CancellationToken cancellationToken = default)
    {
        // Across all gyms on purpose (a platform check); the filter is off for this one read.
        var mismatches =
            from m in dbContext.MemberPoints.IgnoreQueryFilters().AsNoTracking()
            let sum = dbContext.PointTransactions.IgnoreQueryFilters().Where(t => t.WorkspaceId == m.WorkspaceId && t.UserId == m.UserId).Sum(t => (int?)t.Points) ?? 0
            where m.Balance != sum
            select new { m.WorkspaceId, m.UserId, m.Balance, LedgerSum = sum };
        var total = await mismatches.CountAsync(cancellationToken);
        var found = await mismatches.OrderBy(r => r.WorkspaceId).ThenBy(r => r.UserId).Take(take).ToListAsync(cancellationToken);
        var rows = found.Select(r => new LedgerMismatch(r.WorkspaceId, r.UserId, r.Balance, r.LedgerSum)).ToList();
        return (rows, total);
    }
}
