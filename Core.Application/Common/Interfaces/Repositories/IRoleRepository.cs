using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<Role?> GetByIdWithPermissionsAsync(Guid roleId, CancellationToken cancellationToken = default);
    /// <summary>
    /// One page of roles, untracked, ordered by level, name, id (stable). <paramref name="visibleWorkspaceIds"/> limits the
    /// set to global roles plus the custom roles of those workspaces (null = every role, the platform admin view);
    /// <paramref name="search"/> is a case-insensitive match on the role name.
    /// </summary>
    Task<(List<Role> Items, int TotalCount)> GetPagedAsync(IReadOnlyCollection<Guid>? visibleWorkspaceIds, string? search, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>The roles with these ids in one query, untracked.</summary>
    Task<List<Role>> GetByIdsAsync(IEnumerable<Guid> roleIds, CancellationToken cancellationToken = default);

    void Add(Role role);
    void RemoveRolePermissions(Guid roleId);
    void AddRolePermissions(IEnumerable<RolePermission> rolePermissions);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
