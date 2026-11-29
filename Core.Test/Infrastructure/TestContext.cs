using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Test.Infrastructure;

/// <summary>
/// Wraps a DI <see cref="ServiceProvider"/> + a single <see cref="IServiceScope"/> so that
/// every handler runs inside the same scope (matching the real per-request lifetime).
///
/// Always dispose via <c>await using</c> — this flushes scoped services (EF Core DbContext,
/// CallerContextService cache, etc.) between test operations.
/// </summary>
public sealed class TestContext : IAsyncDisposable
{
    private readonly ServiceProvider _root;
    private readonly IServiceScope _scope;

    public TestContext(ServiceProvider root)
    {
        _root = root;
        _scope = root.CreateScope();
    }

    // ── Convenience ───────────────────────────────────────────────────────────

    /// <summary>Shorthand for <c>Get&lt;ISender&gt;()</c> — the MediatR dispatcher.</summary>
    public ISender Sender => Get<ISender>();

    // ── Generic resolution ────────────────────────────────────────────────────

    /// <summary>Resolves a required service from the current scope.</summary>
    public T Get<T>() where T : notnull
        => _scope.ServiceProvider.GetRequiredService<T>();

    // ── Disposal ──────────────────────────────────────────────────────────────

    public async ValueTask DisposeAsync()
    {
        if (_scope is IAsyncDisposable ad)
            await ad.DisposeAsync();
        else
            _scope.Dispose();

        await _root.DisposeAsync();
    }
}
