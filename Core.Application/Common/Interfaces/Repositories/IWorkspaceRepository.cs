using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IWorkspaceRepository
{
    Task<List<Workspace>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Workspace>> GetByIdsAsync(IEnumerable<Guid> workspaceIds, CancellationToken cancellationToken = default);

    /// <summary>Tracked single fetch — use for mutation (rename, activate/deactivate, delete).</summary>
    Task<Workspace?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(Workspace workspace);
    void Remove(Workspace workspace);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
