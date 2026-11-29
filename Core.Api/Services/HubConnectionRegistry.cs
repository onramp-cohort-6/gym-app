using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Core.Api.Services;

/// <summary>
/// Tracks live SignalR hub connections so the API layer can close them when every
/// session is revoked at once. Hubs register on connect and unregister on disconnect;
/// <see cref="SignalRSessionRevocationSignal"/> aborts whatever is still open.
/// </summary>
public sealed class HubConnectionRegistry
{
    private readonly ConcurrentDictionary<string, Hub> _connections = new();

    public void Add(string connectionId, Hub hub) => _connections[connectionId] = hub;

    public void Remove(string connectionId) => _connections.TryRemove(connectionId, out _);

    /// <summary>Snapshot of every currently-open hub connection.</summary>
    public IReadOnlyCollection<Hub> All => _connections.Values.ToArray();
}
