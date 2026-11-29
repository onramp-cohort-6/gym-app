namespace Core.Application.Common.Interfaces;

/// <summary>
/// Realtime broadcast seam for session revocation. The application layer depends on this
/// interface only; the API layer implements it over SignalR so open hub connections are
/// closed when every session is revoked at once.
/// </summary>
public interface ISessionRevocationSignal
{
    /// <summary>
    /// Notify every connected realtime client that all sessions were revoked at
    /// <paramref name="revokedAtUtc"/> — clients should drop local auth state and return
    /// to login. Implementations should also close the underlying connections.
    /// </summary>
    Task NotifyAllSessionsRevokedAsync(DateTimeOffset revokedAtUtc, CancellationToken cancellationToken = default);
}
