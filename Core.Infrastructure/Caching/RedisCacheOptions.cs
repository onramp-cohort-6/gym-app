namespace Core.Infrastructure.Caching;

/// <summary>Bound from the <c>Redis</c> configuration section (env: <c>Redis__ConnectionString</c>, ...).</summary>
public sealed class RedisCacheOptions
{
    public const string SectionName = "Redis";

    /// <summary>StackExchange.Redis connection string, e.g. <c>redis:6379,password=...</c>. Empty disables the cache.</summary>
    public string? ConnectionString { get; set; }

    /// <summary>Prefix for every key. Give each deployed instance its own value when instances share one Redis.</summary>
    public string KeyPrefix { get; set; } = "starter";

    /// <summary>Safety-net expiry. Explicit invalidation is the primary mechanism, so a missed one heals within this time.</summary>
    public int TtlSeconds { get; set; } = 120;

    /// <summary>Per-command timeout; a slow Redis must not make requests slower than PostgreSQL would.</summary>
    public int CommandTimeoutMs { get; set; } = 250;

    /// <summary>After a Redis failure the cache is skipped for this long before it is tried again.</summary>
    public int FailureBackoffSeconds { get; set; } = 5;
}
