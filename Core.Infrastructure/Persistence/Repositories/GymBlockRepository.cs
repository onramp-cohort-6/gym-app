using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Application.Common.Interfaces;
using Core.Domain.Gyms;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class GymBlockRepository(CoreDbContext dbContext, ITenantScope tenantScope) : IGymBlockRepository
{
    public async Task<Result<T>> RunExclusiveAsync<T>(
        Guid workspaceId, Guid userId, bool lockUserRequests, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            // A retried attempt must not save what the failed one added.
            dbContext.ChangeTracker.Clear();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // Always the person first, then the pair, so two holders cannot wait on each other.
            if (lockUserRequests)
                await LockAsync($"join-requests:{userId}", cancellationToken);
            await LockAsync($"gym-join:{workspaceId}:{userId}", cancellationToken);

            var result = await work();
            if (result.IsSuccess)
                await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }

    private Task LockAsync(string key, CancellationToken cancellationToken) =>
        dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);

    public async Task<bool> IsBlockedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass("join: is this person blocked by the gym they ask to join");
        return await dbContext.GymBlocks.AsNoTracking().AnyAsync(b => b.WorkspaceId == workspaceId && b.UserId == userId, cancellationToken);
    }

    public async Task AddAsync(GymBlock block, CancellationToken cancellationToken = default)
    {
        dbContext.GymBlocks.Add(block);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    // The session gym's tenant filter applies to these two on top of the explicit WorkspaceId.
    public Task<int> RemoveAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.GymBlocks.Where(b => b.WorkspaceId == workspaceId && b.UserId == userId).ExecuteDeleteAsync(cancellationToken);

    public async Task<(List<BlockedPersonRecord> Items, int TotalCount)> ListAsync(
        Guid workspaceId, PageRequest page, CancellationToken cancellationToken = default)
    {
        var query = dbContext.GymBlocks.AsNoTracking().Where(b => b.WorkspaceId == workspaceId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(b => b.BlockedAt).ThenBy(b => b.UserId)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Join(dbContext.Users, b => b.UserId, u => u.Id, (b, u) => new { b, u })
            .OrderByDescending(x => x.b.BlockedAt).ThenBy(x => x.b.UserId)
            .Select(x => new BlockedPersonRecord(
                x.b.UserId, x.u.FirstName, x.u.LastName, x.u.Username, x.u.ProfilePicUrl, x.b.BlockedAt,
                dbContext.Users.Where(s => s.Id == x.b.BlockedByUserId).Select(s => ((s.FirstName ?? "") + " " + (s.LastName ?? "")).Trim()).FirstOrDefault()))
            .ToListAsync(cancellationToken);
        return (items, total);
    }
}
