using System.Collections.Concurrent;

namespace Core.Api.Services;

/// <summary>
/// Which open hub connections sit in which gym group (<c>gym_{workspaceId}</c>), so a person who stops being an active
/// member can be taken out of the group at once (<see cref="SignalRGymGroupEviction"/>). Process-local, like
/// <see cref="HubConnectionRegistry"/>; a connection is added only after the hub checked the membership.
/// </summary>
public sealed class GymGroupConnections
{
    private readonly ConcurrentDictionary<string, (Guid UserId, Guid WorkspaceId)> _connections = new();

    /// <summary>The group name of a gym's live events.</summary>
    public static string GroupName(Guid workspaceId) => $"gym_{workspaceId}";

    public void Add(string connectionId, Guid userId, Guid workspaceId) => _connections[connectionId] = (userId, workspaceId);

    public void Remove(string connectionId) => _connections.TryRemove(connectionId, out _);

    /// <summary>Connection ids of this user in this gym's group, removed from the map (they leave the group next).</summary>
    public IReadOnlyList<string> TakeFor(Guid userId, Guid workspaceId)
    {
        var ids = _connections.Where(c => c.Value.UserId == userId && c.Value.WorkspaceId == workspaceId).Select(c => c.Key).ToList();
        foreach (var id in ids)
            _connections.TryRemove(id, out _);
        return ids;
    }
}
