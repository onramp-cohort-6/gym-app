using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IApiKeyRepository
{
    /// <summary>Untracked, with Workspace loaded: the authentication lookup by the SHA-256 of the presented key.</summary>
    Task<ApiKey?> GetByHashAsync(string keyHash, CancellationToken cancellationToken = default);

    /// <summary>Untracked, with Workspace loaded: re-evaluating a key already authenticated in this request.</summary>
    Task<ApiKey?> GetByIdAsync(Guid apiKeyId, CancellationToken cancellationToken = default);

    /// <summary>Tracked, scoped to the workspace so an id from another workspace is simply not found. Used by revoke.</summary>
    Task<ApiKey?> GetInWorkspaceAsync(Guid workspaceId, Guid apiKeyId, CancellationToken cancellationToken = default);

    /// <summary>One page of the workspace's keys (revoked and expired included), newest first then id, untracked, and the total count.</summary>
    Task<(List<ApiKey> Items, int TotalCount)> ListPagedByWorkspaceAsync(Guid workspaceId, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Keys that are neither revoked nor expired — for the per-workspace limit.</summary>
    Task<int> CountActiveAsync(Guid workspaceId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stamps last-used time and IP in one statement, only when the stored value is missing or older than
    /// <paramref name="minInterval"/> — so a busy integration costs one write a minute, not one per request.
    /// </summary>
    Task TouchLastUsedAsync(Guid apiKeyId, DateTimeOffset now, string? ipAddress, TimeSpan minInterval, CancellationToken cancellationToken = default);

    /// <summary>Adds the key and saves it only while the workspace has fewer than <paramref name="maxActive"/> active keys, counted under a per-workspace lock so parallel creates cannot all pass the check (the plain count-then-add could). False when the limit is reached; nothing is saved then.</summary>
    Task<bool> TryAddWithinLimitAsync(ApiKey apiKey, int maxActive, DateTimeOffset now, CancellationToken cancellationToken = default);

    void Add(ApiKey apiKey);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
