using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Limits;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class WorkspaceMembershipRepository(
    CoreDbContext dbContext,
    ILogger<WorkspaceMembershipRepository> logger) : IWorkspaceMembershipRepository
{
    public async Task<List<WorkspaceMembership>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Include(m => m.Workspace)
                .Include(m => m.Role)
                .Where(m => m.UserId == userId && m.IsActive)
                .OrderBy(m => m.Workspace.Name)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(GetByUserIdAsync), userId);
            throw;
        }
    }

    public async Task<WorkspaceMembership?> GetAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Include(m => m.Workspace)
                .Include(m => m.Role)
                .FirstOrDefaultAsync(m => m.UserId == userId && m.WorkspaceId == workspaceId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId} WorkspaceId={WorkspaceId}", nameof(WorkspaceMembershipRepository), nameof(GetAsync), userId, workspaceId);
            throw;
        }
    }

    public async Task<List<WorkspaceMembership>> ListByWorkspaceIdAsync(Guid workspaceId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Include(m => m.User)
                .Include(m => m.Role)
                .Where(m => m.WorkspaceId == workspaceId)
                .OrderBy(m => m.JoinedAt)
                .Take(ListLimits.WorkspaceMembers)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceMembershipRepository), nameof(ListByWorkspaceIdAsync), workspaceId);
            throw;
        }
    }

    public async Task<Dictionary<Guid, Guid>> GetFallbackWorkspaceIdsAsync(IReadOnlyCollection<Guid> userIds, Guid excludedWorkspaceId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (userIds.Count == 0)
                return [];

            var ids = userIds.ToList();
            var rows = await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Where(m => ids.Contains(m.UserId) && m.IsActive && m.WorkspaceId != excludedWorkspaceId)
                .OrderBy(m => m.Workspace.Name)
                .Select(m => new { m.UserId, m.WorkspaceId })
                .ToListAsync(cancellationToken);
            return rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.First().WorkspaceId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceMembershipRepository), nameof(GetFallbackWorkspaceIdsAsync));
            throw;
        }
    }

    public async Task<List<WorkspaceMembership>> GetByWorkspaceIdAsync(Guid workspaceId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .Include(m => m.User)
                .Include(m => m.Role)
                .Where(m => m.WorkspaceId == workspaceId)
                .OrderBy(m => m.JoinedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceMembershipRepository), nameof(GetByWorkspaceIdAsync), workspaceId);
            throw;
        }
    }

    public async Task<List<WorkspaceMembership>> GetActiveAdminMembershipsByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Include(m => m.Workspace)
                .Include(m => m.Role)
                .Where(m => m.UserId == userId && m.IsActive && m.Role.Level <= 1)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(GetActiveAdminMembershipsByUserIdAsync), userId);
            throw;
        }
    }

    public async Task<List<WorkspaceMembership>> GetAdminsByWorkspaceIdsAsync(IEnumerable<Guid> workspaceIds, CancellationToken cancellationToken = default)
    {
        try
        {
            var ids = workspaceIds.ToList();
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Include(m => m.User)
                .Include(m => m.Role)
                .Where(m => ids.Contains(m.WorkspaceId) && m.IsActive && m.Role.Level <= 1)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceMembershipRepository), nameof(GetAdminsByWorkspaceIdsAsync));
            throw;
        }
    }

    public async Task<bool> ExistsForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .AnyAsync(m => m.UserId == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(ExistsForUserAsync), userId);
            throw;
        }
    }

    public async Task<bool> HasActiveMembershipInManagedWorkspaceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .AnyAsync(m => m.UserId == userId && m.IsActive && m.Workspace.IsActive && !m.Workspace.IsSuspended
                               && m.Workspace.Kind == WorkspaceKind.Managed, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(HasActiveMembershipInManagedWorkspaceAsync), userId);
            throw;
        }
    }

    public async Task<List<Guid>> GetActiveUserIdsByWorkspaceIdsAsync(IEnumerable<Guid> workspaceIds, CancellationToken cancellationToken = default)
    {
        try
        {
            var ids = workspaceIds.ToList();
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Where(m => ids.Contains(m.WorkspaceId) && m.IsActive && m.User.IsActive && !m.User.IsDeleted)
                .Select(m => m.UserId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceMembershipRepository), nameof(GetActiveUserIdsByWorkspaceIdsAsync));
            throw;
        }
    }

    public async Task<List<Guid>> GetConnectedUserIdsAsync(Guid userId, Guid? workspaceId, CancellationToken cancellationToken = default)
    {
        try
        {
            var myWorkspaceIds = dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Where(m => m.UserId == userId && m.IsActive && (workspaceId == null || m.WorkspaceId == workspaceId));

            if (workspaceId is not null && !await myWorkspaceIds.AnyAsync(cancellationToken))
                return []; // Not a member of that workspace — nothing is "shared" with it.

            var myWorkspaceIdValues = myWorkspaceIds.Select(m => m.WorkspaceId);

            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Where(m => m.IsActive && myWorkspaceIdValues.Contains(m.WorkspaceId) && m.UserId != userId)
                .Select(m => m.UserId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(GetConnectedUserIdsAsync), userId);
            throw;
        }
    }

    public void Add(WorkspaceMembership membership)
    {
        try
        {
            dbContext.WorkspaceMemberships.Add(membership);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(Add), membership.UserId);
            throw;
        }
    }

    public void Remove(WorkspaceMembership membership)
    {
        try
        {
            dbContext.WorkspaceMemberships.Remove(membership);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(Remove), membership.UserId);
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceMembershipRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
