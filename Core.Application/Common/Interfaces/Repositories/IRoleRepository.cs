using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IRoleRepository
{
    Task<Role?> GetByIdAsync(Guid roleId, CancellationToken cancellationToken = default);
    Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<Role?> GetByIdWithPermissionsAsync(Guid roleId, CancellationToken cancellationToken = default);
    /// <summary>Every role (platform admin view), capped at <c>ListLimits.Roles</c>.</summary>
    Task<List<Role>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>The roles with these ids in one query, untracked.</summary>
    Task<List<Role>> GetByIdsAsync(IEnumerable<Guid> roleIds, CancellationToken cancellationToken = default);

    Task<List<Role>> GetVisibleAsync(IEnumerable<Guid> visibleWorkspaceIds, CancellationToken cancellationToken = default);
    void Add(Role role);
    void RemoveRolePermissions(Guid roleId);
    void AddRolePermissions(IEnumerable<RolePermission> rolePermissions);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
