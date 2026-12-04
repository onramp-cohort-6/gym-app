using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ApiKeyRepository(
    CoreDbContext dbContext,
    ILogger<ApiKeyRepository> logger) : IApiKeyRepository
{
    public async Task<ApiKey?> GetByHashAsync(string keyHash, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.ApiKeys
                .AsNoTracking()
                .Include(k => k.Workspace)
                .FirstOrDefaultAsync(k => k.KeyHash == keyHash, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(ApiKeyRepository), nameof(GetByHashAsync));
            throw;
        }
    }

    public async Task<ApiKey?> GetByIdAsync(Guid apiKeyId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.ApiKeys
                .AsNoTracking()
                .Include(k => k.Workspace)
                .FirstOrDefaultAsync(k => k.Id == apiKeyId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. ApiKeyId={ApiKeyId}", nameof(ApiKeyRepository), nameof(GetByIdAsync), apiKeyId);
            throw;
        }
    }

    public async Task<ApiKey?> GetInWorkspaceAsync(Guid workspaceId, Guid apiKeyId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.ApiKeys
                .FirstOrDefaultAsync(k => k.Id == apiKeyId && k.WorkspaceId == workspaceId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(ApiKeyRepository), nameof(GetInWorkspaceAsync), workspaceId);
            throw;
        }
    }

    public async Task<(List<ApiKey> Items, int TotalCount)> ListPagedByWorkspaceAsync(
        Guid workspaceId, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.ApiKeys
                .AsNoTracking()
                .Where(k => k.WorkspaceId == workspaceId);

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(k => k.CreatedAt)
                .ThenBy(k => k.Id)
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(ApiKeyRepository), nameof(ListPagedByWorkspaceAsync), workspaceId);
            throw;
        }
    }

    public async Task<int> CountActiveAsync(Guid workspaceId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.ApiKeys
                .CountAsync(k => k.WorkspaceId == workspaceId && k.RevokedAt == null && (k.ExpiresAt == null || k.ExpiresAt > now), cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(ApiKeyRepository), nameof(CountActiveAsync), workspaceId);
            throw;
        }
    }

    public async Task TouchLastUsedAsync(Guid apiKeyId, DateTimeOffset now, string? ipAddress, TimeSpan minInterval, CancellationToken cancellationToken = default)
    {
        try
        {
            var staleBefore = now - minInterval;
            await dbContext.ApiKeys
                .Where(k => k.Id == apiKeyId && (k.LastUsedAt == null || k.LastUsedAt < staleBefore))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(k => k.LastUsedAt, now)
                    .SetProperty(k => k.LastUsedIp, ipAddress), cancellationToken);
        }
        catch (Exception ex)
        {
            // Bookkeeping must never fail an otherwise valid request.
            logger.LogWarning(ex, "{Repository}.{Method} failed. ApiKeyId={ApiKeyId}", nameof(ApiKeyRepository), nameof(TouchLastUsedAsync), apiKeyId);
        }
    }

    public async Task<bool> TryAddWithinLimitAsync(ApiKey apiKey, int maxActive, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        try
        {
            // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
            var strategy = dbContext.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                // One creator per workspace at a time: the lock is held until this transaction ends.
                await dbContext.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({apiKey.WorkspaceId.ToString()}, 0))", cancellationToken);

                var active = await dbContext.ApiKeys.CountAsync(
                    k => k.WorkspaceId == apiKey.WorkspaceId && k.RevokedAt == null && (k.ExpiresAt == null || k.ExpiresAt > now), cancellationToken);
                if (active >= maxActive)
                    return false;

                dbContext.ApiKeys.Add(apiKey);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return true;
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(ApiKeyRepository), nameof(TryAddWithinLimitAsync), apiKey.WorkspaceId);
            throw;
        }
    }

    public void Add(ApiKey apiKey)
    {
        try
        {
            dbContext.ApiKeys.Add(apiKey);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(ApiKeyRepository), nameof(Add), apiKey.WorkspaceId);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(ApiKeyRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
