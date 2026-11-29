using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Infrastructure.Identity;

/// <summary>
/// Singleton backing <see cref="IAccessTokenCutoff"/> for JWT bearer validation.
/// Reads <c>AppSettings.TokensValidAfter</c> through a short-lived in-memory cache so
/// authentication never pays a database read per request. The revoke-all-sessions
/// command writes the cutoff through <see cref="SetValidAfterAsync"/>, which commits
/// via a fresh scope and refreshes the cache in place; other instances converge
/// within <see cref="CacheLifetime"/>.
/// </summary>
public sealed class AccessTokenCutoff(
    IServiceScopeFactory scopeFactory,
    ILogger<AccessTokenCutoff> logger) : IAccessTokenCutoff
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _loaded;
    private DateTimeOffset _loadedAtUtc;
    private DateTimeOffset? _validAfterUtc;

    public async Task<bool> IsRevokedAsync(DateTimeOffset issuedAtUtc, CancellationToken cancellationToken = default)
    {
        var validAfter = await GetValidAfterAsync(cancellationToken);
        return AccessTokenCutoffRule.IsRevoked(issuedAtUtc, validAfter);
    }

    public void Invalidate()
    {
        _loaded = false;
    }

    public async Task SetValidAfterAsync(DateTimeOffset validAfterUtc, CancellationToken cancellationToken = default)
    {
        // Serialized with cache reloads so a concurrent read can never cache the
        // pre-write value after this commit.
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IAppSettingsRepository>();
            var settings = await repository.GetAsync(cancellationToken);
            settings.TokensValidAfter = validAfterUtc;
            await repository.SaveChangesAsync(cancellationToken);

            // The committed value is known — refresh the cache in place rather than
            // dropping it, so the next validation read pays no extra database hit.
            _validAfterUtc = validAfterUtc;
            _loadedAtUtc = DateTimeOffset.UtcNow;
            _loaded = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<DateTimeOffset?> GetValidAfterAsync(CancellationToken cancellationToken)
    {
        if (_loaded && DateTimeOffset.UtcNow - _loadedAtUtc < CacheLifetime)
            return _validAfterUtc;

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!_loaded || DateTimeOffset.UtcNow - _loadedAtUtc >= CacheLifetime)
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var settings = await scope.ServiceProvider
                        .GetRequiredService<IAppSettingsRepository>()
                        .GetAsync(cancellationToken);
                    _validAfterUtc = settings.TokensValidAfter;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A settings read must never take down authentication — serve the
                    // last known cutoff (or none before the first successful load) and
                    // retry after the normal cache window.
                    logger.LogWarning(ex, "AccessTokenCutoff reload failed — serving last cached value");
                }

                _loadedAtUtc = DateTimeOffset.UtcNow;
                _loaded = true;
            }

            return _validAfterUtc;
        }
        finally
        {
            _gate.Release();
        }
    }
}
