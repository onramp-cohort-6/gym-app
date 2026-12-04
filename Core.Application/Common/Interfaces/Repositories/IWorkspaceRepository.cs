using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IWorkspaceRepository
{
    /// <summary>
    /// One page of workspaces, untracked, ordered by name then id (stable). <paramref name="workspaceIds"/> limits the
    /// set (null = every workspace); <paramref name="search"/> is a case-insensitive match on name or display name.
    /// </summary>
    Task<(List<Workspace> Items, int TotalCount)> GetPagedAsync(IReadOnlyCollection<Guid>? workspaceIds, string? search, PageRequest page, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Workspace>> GetByIdsAsync(IEnumerable<Guid> workspaceIds, CancellationToken cancellationToken = default);

    /// <summary>Tracked batch fetch (one query) of the workspaces with these ids — use for mutating several at once.</summary>
    Task<List<Workspace>> GetTrackedByIdsAsync(IReadOnlyCollection<Guid> workspaceIds, CancellationToken cancellationToken = default);

    /// <summary>Tracked single fetch — use for mutation (rename, activate/deactivate, delete).</summary>
    Task<Workspace?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(Workspace workspace);
    void Remove(Workspace workspace);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
