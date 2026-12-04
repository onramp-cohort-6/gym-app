using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class RoleRepository : IRoleRepository
{
    private readonly CoreDbContext _dbContext;
    private readonly ILogger<RoleRepository> _logger;

    private readonly IAuthCache _cache;

    // Roles whose permission rows this unit of work changed; their cache entries are dropped around the save.
    private readonly HashSet<Guid> _changedRoles = [];

    public RoleRepository(CoreDbContext dbContext, ILogger<RoleRepository> logger, IAuthCache cache)
    {
        _dbContext = dbContext;
        _logger = logger;
        _cache = cache;
    }

    public async Task<Role?> GetByIdAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Roles.FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. RoleId={RoleId}", nameof(RoleRepository), nameof(GetByIdAsync), roleId);
            throw;
        }
    }

    public async Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Roles.FirstOrDefaultAsync(r => r.Name == name, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. Name={Name}", nameof(RoleRepository), nameof(GetByNameAsync), name);
            throw;
        }
    }

    public async Task<Role?> GetByIdWithPermissionsAsync(Guid roleId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _dbContext.Roles
                .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. RoleId={RoleId}", nameof(RoleRepository), nameof(GetByIdWithPermissionsAsync), roleId);
            throw;
        }
    }

    public async Task<(List<Role> Items, int TotalCount)> GetPagedAsync(
        IReadOnlyCollection<Guid>? visibleWorkspaceIds, string? search, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _dbContext.Roles.AsNoTracking();

            if (visibleWorkspaceIds is not null)
            {
                var workspaceIds = visibleWorkspaceIds.ToList();
                query = query.Where(r => r.WorkspaceId == null || workspaceIds.Contains(r.WorkspaceId.Value));
            }

            if (search is not null)
            {
                var pattern = SearchPattern.Contains(search);
                query = query.Where(r => EF.Functions.ILike(r.Name, pattern, "\\"));
            }

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderBy(r => r.Level)
                .ThenBy(r => r.Name)
                .ThenBy(r => r.Id)
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(RoleRepository), nameof(GetPagedAsync));
            throw;
        }
    }

    public async Task<List<Role>> GetByIdsAsync(IEnumerable<Guid> roleIds, CancellationToken cancellationToken = default)
    {
        try
        {
            var ids = roleIds.Distinct().ToList();
            return await _dbContext.Roles
                .AsNoTracking()
                .Where(r => ids.Contains(r.Id))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(RoleRepository), nameof(GetByIdsAsync));
            throw;
        }
    }

    public void Add(Role role)
    {
        try
        {
            _dbContext.Roles.Add(role);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. RoleId={RoleId}", nameof(RoleRepository), nameof(Add), role.Id);
            throw;
        }
    }

    public void RemoveRolePermissions(Guid roleId)
    {
        try
        {
            _changedRoles.Add(roleId);
            var existing = _dbContext.RolePermissions.Where(rp => rp.RoleId == roleId);
            _dbContext.RolePermissions.RemoveRange(existing);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed. RoleId={RoleId}", nameof(RoleRepository), nameof(RemoveRolePermissions), roleId);
            throw;
        }
    }

    public void AddRolePermissions(IEnumerable<RolePermission> rolePermissions)
    {
        try
        {
            var list = rolePermissions.ToList();
            foreach (var rp in list) _changedRoles.Add(rp.RoleId);
            _dbContext.RolePermissions.AddRange(list);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(RoleRepository), nameof(AddRolePermissions));
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_changedRoles.Count == 0)
                return await _dbContext.SaveChangesAsync(cancellationToken);

            // Dropped BEFORE the commit and AFTER it (a reader that repopulated the old value in between must
            // not keep it). If Redis is down the cache bypasses itself for a full TTL, so nothing stale is served.
            var keys = _changedRoles.Select(AuthCacheKeys.RolePermissions).ToList();
            await _cache.RemoveAsync(keys, cancellationToken);
            var saved = await _dbContext.SaveChangesAsync(cancellationToken);
            await _cache.RemoveAsync(keys, cancellationToken);
            _changedRoles.Clear();
            return saved;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Repository}.{Method} failed", nameof(RoleRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
