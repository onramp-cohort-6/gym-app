using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Default no-op signal used in tests and any non-API host. The API layer overrides
/// this registration with the SignalR implementation that closes hub connections.
/// </summary>
internal sealed class NullSessionRevocationSignal : ISessionRevocationSignal
{
    public Task NotifyAllSessionsRevokedAsync(DateTimeOffset revokedAtUtc, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
