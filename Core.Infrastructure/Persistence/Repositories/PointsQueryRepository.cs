using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.CheckIns;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Subject to the tenancy filter: only rows of the session gym are visible.</summary>
public sealed class PointsQueryRepository(CoreDbContext dbContext) : IPointsQueryRepository
{
    public Task<MemberPoints?> GetMemberPointsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.MemberPoints.AsNoTracking().FirstOrDefaultAsync(m => m.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Level>> GetLevelsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Levels.AsNoTracking().OrderBy(l => l.LevelNumber).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DateOnly>> GetAcceptedCheckInDatesAsync(Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        await dbContext.CheckIns.AsNoTracking()
            .Where(c => c.UserId == userId && c.Status == CheckInStatus.Accepted && c.LocalDate >= from && c.LocalDate <= to)
            .OrderBy(c => c.LocalDate).Select(c => c.LocalDate).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<string, int>> GetPayingRulesAsync(IReadOnlyCollection<string> codes, CancellationToken cancellationToken = default) =>
        await dbContext.PointRules.AsNoTracking()
            .Where(r => codes.Contains(r.Code) && r.IsEnabled && r.Points > 0)
            .ToDictionaryAsync(r => r.Code, r => r.Points, cancellationToken);

    public Task<DoublePointsWindow?> GetActiveWindowAsync(DateTimeOffset at, CancellationToken cancellationToken = default) =>
        dbContext.DoublePointsWindows.AsNoTracking().Where(w => w.StartsAt <= at && w.EndsAt > at)
            .OrderByDescending(w => w.Multiplier).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PointTransactionRow>> GetTransactionsAsync(
        Guid userId, bool? earned, (DateTimeOffset OccurredAt, Guid Id)? after, int take, CancellationToken cancellationToken = default)
    {
        var query = dbContext.PointTransactions.AsNoTracking().Where(t => t.UserId == userId);
        if (earned == true)
            query = query.Where(t => t.Points > 0);
        else if (earned == false)
            query = query.Where(t => t.Points < 0);

        if (after is { } cursor)
            query = query.Where(t => t.OccurredAt < cursor.OccurredAt || (t.OccurredAt == cursor.OccurredAt && t.Id.CompareTo(cursor.Id) < 0));

        var rows = await query.OrderByDescending(t => t.OccurredAt).ThenByDescending(t => t.Id).Take(take)
            .GroupJoin(dbContext.PointRules.AsNoTracking(), t => t.RuleId, r => r.Id, (t, rules) => new { Transaction = t, Rules = rules })
            .SelectMany(x => x.Rules.DefaultIfEmpty(), (x, r) => new { x.Transaction, Code = r == null ? null : r.Code })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new PointTransactionRow(r.Transaction, r.Code)).ToList();
    }
}
