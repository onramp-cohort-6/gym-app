using Core.Application.Common.Interfaces;

namespace Core.Test;

/// <summary>
/// Test double that records the revocation broadcast instead of touching SignalR,
/// so tests can assert the revoke-all-sessions command actually fires it.
/// </summary>
internal sealed class CapturingSessionRevocationSignal : ISessionRevocationSignal
{
    public bool Called { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public Task NotifyAllSessionsRevokedAsync(DateTimeOffset revokedAtUtc, CancellationToken cancellationToken = default)
    {
        Called = true;
        RevokedAtUtc = revokedAtUtc;
        return Task.CompletedTask;
    }
}
