namespace Core.Application.Common.Interfaces;

/// <summary>
/// Takes a user out of the live gym event group (<c>gym_{workspaceId}</c>) of every open SignalR connection, so a person who
/// left, was removed, was rejected or turned Pending stops receiving gym events at once instead of at the next reconnect.
/// Call it after the change is saved. Never throws.
/// </summary>
public interface IGymGroupEviction
{
    Task EvictAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
}
