using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class PointAdminRepository(CoreDbContext dbContext) : IPointAdminRepository
{
    public async Task<IReadOnlyList<PointRule>> ListRulesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.PointRules.AsNoTracking().ToListAsync(cancellationToken);

    public Task<PointRule?> GetRuleAsync(string code, CancellationToken cancellationToken = default) =>
        dbContext.PointRules.FirstOrDefaultAsync(r => r.Code == code, cancellationToken);

    public async Task<IReadOnlyList<DoublePointsWindow>> ListWindowsAsync(CancellationToken cancellationToken = default) =>
        await dbContext.DoublePointsWindows.AsNoTracking().OrderByDescending(w => w.StartsAt).ThenBy(w => w.Id).ToListAsync(cancellationToken);

    public Task<DoublePointsWindow?> GetWindowAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.DoublePointsWindows.FirstOrDefaultAsync(w => w.Id == id, cancellationToken);

    public Task<bool> WindowOverlapsAsync(DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptId, CancellationToken cancellationToken = default) =>
        dbContext.DoublePointsWindows.AsNoTracking().AnyAsync(w => w.Id != exceptId && w.StartsAt < endsAt && w.EndsAt > startsAt, cancellationToken);

    public void AddWindow(DoublePointsWindow window) => dbContext.DoublePointsWindows.Add(window);

    public void RemoveWindow(DoublePointsWindow window) => dbContext.DoublePointsWindows.Remove(window);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    public async Task<Result<T>> RunWindowExclusiveAsync<T>(Guid workspaceId, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var key = $"double-points-windows:{workspaceId}";
            await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);

            var result = await work();
            if (result.IsSuccess)
                await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }
}
