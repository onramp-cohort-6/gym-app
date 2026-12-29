using Core.Application.Common.Paging;
using Core.Domain.Gyms;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One blocked person as staff see it.</summary>
public sealed record BlockedPersonRecord(
    Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl, DateTimeOffset BlockedAt, string? BlockedByName);

/// <summary>
/// Blocks of one gym. Every method takes the gym explicitly: the person asking to join is in another session workspace.
/// </summary>
public interface IGymBlockRepository
{
    /// <summary>
    /// Runs <paramref name="work"/> in one transaction that holds the lock of this person in this gym, so a join and a block
    /// of the same person run in turn. With <paramref name="lockUserRequests"/> it first holds the person's own lock, so their
    /// directory requests to different gyms run in turn too (the request limits count, then insert). A failed result rolls back.
    /// </summary>
    Task<Result<T>> RunExclusiveAsync<T>(
        Guid workspaceId, Guid userId, bool lockUserRequests, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default);

    Task<bool> IsBlockedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Saves a new block. Call it inside <see cref="RunExclusiveAsync{T}"/> after <see cref="IsBlockedAsync"/>.</summary>
    Task AddAsync(GymBlock block, CancellationToken cancellationToken = default);

    /// <summary>Deletes the block; returns the rows deleted (0 or 1).</summary>
    Task<int> RemoveAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Offset page, newest first.</summary>
    Task<(List<BlockedPersonRecord> Items, int TotalCount)> ListAsync(Guid workspaceId, PageRequest page, CancellationToken cancellationToken = default);
}
