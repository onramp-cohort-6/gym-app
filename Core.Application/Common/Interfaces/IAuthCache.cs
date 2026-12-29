namespace Core.Application.Common.Interfaces;

/// <summary>
/// Shared cache for the data every authenticated request needs (a role's permission names and the
/// feature-switch rows). Entries are always invalidated explicitly by the code that writes the
/// underlying rows, and a short TTL is only the safety net. Implementations never throw and treat
/// any failure as a miss, so an unavailable cache degrades to reading PostgreSQL.
/// </summary>
public interface IAuthCache
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default);

    Task RemoveAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken = default);
}

/// <summary>The cache keys, in one place so a reader and its invalidating writer can never disagree.</summary>
public static class AuthCacheKeys
{
    public static string RolePermissions(Guid roleId) => $"perm:role:{roleId}";

    /// <summary>All explicit switch rows at one level and scope (platform: <see cref="Guid.Empty"/>).</summary>
    public static string Switches(int level, Guid scopeId) => $"feat:{level}:{scopeId}";

    /// <summary>The top 10 of one gym's leaderboard (<paramref name="period"/> is <c>month</c> or <c>all</c>).</summary>
    public static string Leaderboard(Guid workspaceId, string period) => $"lb:{workspaceId}:{period}";
}
