using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;
using Npgsql;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class FeatureSwitchRepository(CoreDbContext dbContext, IAuthCache cache) : IFeatureSwitchRepository
{
    /// <summary>What is cached per (level, scope): just the key and its value — no entity, no tracking.</summary>
    private sealed record Entry(string Key, bool Enabled);

    public async Task<List<FeatureSwitch>> GetApplicableAsync(
        IReadOnlyCollection<string> keys,
        Guid workspaceId,
        Guid membershipId,
        CancellationToken cancellationToken = default)
    {
        var wanted = keys.ToHashSet();
        var result = new List<FeatureSwitch>();

        foreach (var (level, scope) in new[]
                 {
                     (FeatureLevel.Platform, Guid.Empty),
                     (FeatureLevel.Organisation, workspaceId),
                     (FeatureLevel.Membership, membershipId),
                 })
        {
            foreach (var entry in await LoadLevelAsync(level, scope, cancellationToken))
            {
                if (wanted.Contains(entry.Key))
                    result.Add(new FeatureSwitch { Key = entry.Key, Level = level, ScopeId = scope, Enabled = entry.Enabled });
            }
        }

        return result;
    }

    public async Task<bool?> GetPlatformSwitchAsync(string key, CancellationToken cancellationToken = default) =>
        (await LoadLevelAsync(FeatureLevel.Platform, Guid.Empty, cancellationToken))
            .FirstOrDefault(e => e.Key == key)?.Enabled;

    /// <summary>Admin screens read straight from the database so what they show is never a cached copy.</summary>
    public async Task<List<FeatureSwitch>> GetByLevelAsync(FeatureLevel level, Guid scopeId, CancellationToken cancellationToken = default) =>
        await dbContext.FeatureSwitches
            .AsNoTracking()
            .Where(s => s.Level == level && s.ScopeId == scopeId)
            .ToListAsync(cancellationToken);

    public async Task RemoveForWorkspaceAsync(Guid workspaceId, IReadOnlyCollection<Guid> membershipIds, CancellationToken cancellationToken = default)
    {
        var cacheKeys = membershipIds
            .Select(id => AuthCacheKeys.Switches((int)FeatureLevel.Membership, id))
            .Append(AuthCacheKeys.Switches((int)FeatureLevel.Organisation, workspaceId))
            .ToList();

        await cache.RemoveAsync(cacheKeys, cancellationToken);
        await dbContext.FeatureSwitches
            .Where(s => (s.Level == FeatureLevel.Organisation && s.ScopeId == workspaceId) ||
                        (s.Level == FeatureLevel.Membership && membershipIds.Contains(s.ScopeId)))
            .ExecuteDeleteAsync(cancellationToken);
        await cache.RemoveAsync(cacheKeys, cancellationToken);
    }

    public async Task SetAsync(string key, FeatureLevel level, Guid scopeId, bool enabled, CancellationToken cancellationToken = default)
    {
        var cacheKey = new[] { AuthCacheKeys.Switches((int)level, scopeId) };

        // Before the write and after it (no stale re-population). If Redis is down the cache bypasses itself.
        await cache.RemoveAsync(cacheKey, cancellationToken);
        await WriteAsync(key, level, scopeId, enabled, cancellationToken);
        await cache.RemoveAsync(cacheKey, cancellationToken);
    }

    public async Task AddIfMissingAsync(string key, FeatureLevel level, Guid scopeId, bool enabled, CancellationToken cancellationToken = default)
    {
        if (await dbContext.FeatureSwitches.AnyAsync(s => s.Key == key && s.Level == level && s.ScopeId == scopeId, cancellationToken))
            return;

        var row = new FeatureSwitch
        {
            Id = Guid.NewGuid(),
            Key = key,
            Level = level,
            ScopeId = scopeId,
            Enabled = enabled,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        dbContext.FeatureSwitches.Add(row);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another instance created the row first (unique index): theirs stands.
            dbContext.Entry(row).State = EntityState.Detached;
        }

        await cache.RemoveAsync([AuthCacheKeys.Switches((int)level, scopeId)], cancellationToken);
    }

    private async Task<List<Entry>> LoadLevelAsync(FeatureLevel level, Guid scopeId, CancellationToken cancellationToken)
    {
        var cacheKey = AuthCacheKeys.Switches((int)level, scopeId);
        var cached = await cache.GetAsync<List<Entry>>(cacheKey, cancellationToken);
        if (cached is not null) return cached;

        var rows = await dbContext.FeatureSwitches
            .AsNoTracking()
            .Where(s => s.Level == level && s.ScopeId == scopeId)
            .Select(s => new Entry(s.Key, s.Enabled))
            .ToListAsync(cancellationToken);
        await cache.SetAsync(cacheKey, rows, cancellationToken);
        return rows;
    }

    private async Task WriteAsync(string key, FeatureLevel level, Guid scopeId, bool enabled, CancellationToken cancellationToken)
    {
        var row = await dbContext.FeatureSwitches
            .FirstOrDefaultAsync(s => s.Key == key && s.Level == level && s.ScopeId == scopeId, cancellationToken);

        if (row is null)
        {
            dbContext.FeatureSwitches.Add(new FeatureSwitch
            {
                Id = Guid.NewGuid(),
                Key = key,
                Level = level,
                ScopeId = scopeId,
                Enabled = enabled,
                UpdatedAt = DateTimeOffset.UtcNow,
            });
        }
        else
        {
            row.Enabled = enabled;
            row.UpdatedAt = DateTimeOffset.UtcNow;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (row is null)
        {
            // Two admins created the same (key, level, scope) row at once: the unique index
            // rejected the loser, whose intent (a plain set) is applied as an update instead.
            dbContext.ChangeTracker.Clear();
            await dbContext.FeatureSwitches
                .Where(s => s.Key == key && s.Level == level && s.ScopeId == scopeId)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(s => s.Enabled, enabled)
                    .SetProperty(s => s.UpdatedAt, DateTimeOffset.UtcNow), cancellationToken);
        }
    }
}
