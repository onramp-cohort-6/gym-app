using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Caching;

/// <summary>
/// Redis-backed <see cref="IAuthCache"/>. Fails open: any Redis error is logged, counts as a miss, and
/// pauses the cache briefly so a dead Redis costs one fast failure, not one timeout per request.
/// A FAILED INVALIDATION is the one dangerous case (an old value could survive in Redis), so after one the
/// cache is bypassed for the full TTL — by then every entry written before the failure has expired.
/// </summary>
public sealed class RedisAuthCache : IAuthCache, IDisposable
{
    private readonly RedisCacheOptions _options;
    private readonly ILogger<RedisAuthCache> _logger;
    private readonly Lazy<ConnectionMultiplexer> _connection;
    private long _bypassUntilTicks;

    public RedisAuthCache(IOptions<RedisCacheOptions> options, ILogger<RedisAuthCache> logger)
    {
        _options = options.Value;
        _logger = logger;
        _connection = new Lazy<ConnectionMultiplexer>(() =>
        {
            var config = ConfigurationOptions.Parse(_options.ConnectionString!);
            config.AbortOnConnectFail = false;
            config.ConnectTimeout = 2000;
            config.AsyncTimeout = _options.CommandTimeoutMs;
            config.SyncTimeout = _options.CommandTimeoutMs;
            return ConnectionMultiplexer.Connect(config);
        });
    }

    private bool Bypassed => DateTime.UtcNow.Ticks < Interlocked.Read(ref _bypassUntilTicks);

    private string Key(string key) => $"{_options.KeyPrefix}:{key}";

    private void Bypass(TimeSpan duration) =>
        Interlocked.Exchange(ref _bypassUntilTicks, DateTime.UtcNow.Add(duration).Ticks);

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (Bypassed) return default;
        try
        {
            var value = await _connection.Value.GetDatabase().StringGetAsync(Key(key));
            return value.HasValue ? JsonSerializer.Deserialize<T>((string)value!) : default;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis read failed for {Key}; falling back to the database", key);
            Bypass(TimeSpan.FromSeconds(_options.FailureBackoffSeconds));
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        if (Bypassed) return;
        try
        {
            await _connection.Value.GetDatabase().StringSetAsync(
                Key(key), JsonSerializer.Serialize(value), TimeSpan.FromSeconds(_options.TtlSeconds));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis write failed for {Key}", key);
            Bypass(TimeSpan.FromSeconds(_options.FailureBackoffSeconds));
        }
    }

    public async Task RemoveAsync(IReadOnlyCollection<string> keys, CancellationToken cancellationToken = default)
    {
        if (keys.Count == 0) return;
        try
        {
            await _connection.Value.GetDatabase().KeyDeleteAsync(keys.Select(k => (RedisKey)Key(k)).ToArray());
        }
        catch (Exception ex)
        {
            // The old value may still be in Redis: do not serve from the cache until it has surely expired.
            _logger.LogError(ex, "Redis invalidation failed for {Keys}; cache bypassed for {Ttl}s", keys, _options.TtlSeconds);
            Bypass(TimeSpan.FromSeconds(_options.TtlSeconds));
        }
    }

    public void Dispose()
    {
        if (_connection.IsValueCreated) _connection.Value.Dispose();
    }
}
