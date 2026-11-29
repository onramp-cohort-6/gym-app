using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Caching;

/// <summary>Used when no Redis connection string is configured: every read is a miss, so PostgreSQL is always read.</summary>
public sealed class NoOpAuthCache : IAuthCache
{
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) => Task.FromResult(default(T));

    public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RemoveAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
