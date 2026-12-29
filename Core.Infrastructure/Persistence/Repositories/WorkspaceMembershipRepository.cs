using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Models;
using Core.Application.Common.Paging;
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

    public async Task<List<MyWorkspaceRow>> ListMyWorkspacesAsync(Guid userId, bool includePending = false, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Where(m => m.UserId == userId && (m.IsActive || (includePending && m.Status == MembershipStatus.Pending)))
                .OrderBy(m => m.Workspace.Name)
                .ThenBy(m => m.WorkspaceId)
                .Select(m => new MyWorkspaceRow(
                    m.WorkspaceId,
                    m.Workspace.Name,
                    m.RoleId,
                    m.Role.Name,
                    m.Role.Level,
                    m.Workspace.IsActive && !m.Workspace.IsSuspended,
                    m.Workspace.Kind,
                    m.Workspace.DisplayName,
                    m.Workspace.LogoUrl,
                    m.Workspace.TimeZone,
                    m.Workspace.Currency,
                    m.Status))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(WorkspaceMembershipRepository), nameof(ListMyWorkspacesAsync), userId);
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
                .Where(m => m.UserId == userId && m.WorkspaceId == workspaceId)
                // A user can hold old rows next to the current one (ER v4.2): the same order as CurrentMembership.Rank.
                .OrderBy(m => m.Status == MembershipStatus.Active ? 0 : m.Status == MembershipStatus.Pending ? 1
                    : m.Status == MembershipStatus.Cancelled ? 3 : 2)
                .ThenByDescending(m => m.JoinedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId} WorkspaceId={WorkspaceId}", nameof(WorkspaceMembershipRepository), nameof(GetAsync), userId, workspaceId);
            throw;
        }
    }

    public async Task<(List<WorkspaceMembership> Items, int TotalCount)> ListPagedByWorkspaceIdAsync(
        Guid workspaceId, string? search, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.WorkspaceMemberships
                .AsNoTracking()
                // Status, not IsActive: a suspended or deactivated member keeps Status Active and must stay listed so
                // staff can turn them back on. Waiting, rejected and left people are not members.
                .Where(m => m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Active);

            if (search is not null)
            {
                var pattern = SearchPattern.Contains(search);
                query = query.Where(m =>
                    (m.User.Email != null && EF.Functions.ILike(m.User.Email, pattern, "\\"))
                    || (m.User.Username != null && EF.Functions.ILike(m.User.Username, pattern, "\\"))
                    || (m.User.FirstName != null && EF.Functions.ILike(m.User.FirstName, pattern, "\\"))
                    || (m.User.LastName != null && EF.Functions.ILike(m.User.LastName, pattern, "\\")));
            }

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .Include(m => m.User)
                .Include(m => m.Role)
                .OrderBy(m => m.JoinedAt)
                .ThenBy(m => m.UserId)
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceMembershipRepository), nameof(ListPagedByWorkspaceIdAsync), workspaceId);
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

    public async Task<bool> TrySaveNewMembershipAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_WorkspaceMemberships_UserId_WorkspaceId"
        })
        {
            // A parallel join by the same person won. Drop what this request added so nothing half-saved stays tracked.
            foreach (var entry in dbContext.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                entry.State = EntityState.Detached;
            return false;
        }
    }

    public async Task<int> DecideJoinAsync(
        Guid workspaceId, Guid userId, MembershipStatus newStatus, Guid decidedByUserId, DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var active = newStatus == MembershipStatus.Active;
        return await dbContext.WorkspaceMemberships
            .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.Status == MembershipStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.Status, newStatus)
                .SetProperty(m => m.IsActive, active)
                .SetProperty(m => m.ApprovedByUserId, (Guid?)decidedByUserId)
                .SetProperty(m => m.ApprovedAt, (DateTimeOffset?)now)
                .SetProperty(m => m.UpdatedAt, (DateTimeOffset?)now), cancellationToken);
    }

    public Task<bool> HasAnyAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.WorkspaceMemberships.AsNoTracking().AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, cancellationToken);

    public Task<List<WorkspaceMembership>> ListPendingByUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.WorkspaceMemberships
            .AsNoTracking()
            .Include(m => m.Workspace)
            .Where(m => m.UserId == userId && m.Status == MembershipStatus.Pending)
            .OrderByDescending(m => m.JoinedAt)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

    public Task<int> CancelPendingAsync(Guid membershipId, Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default) =>
        dbContext.WorkspaceMemberships
            .Where(m => m.Id == membershipId && m.UserId == userId && m.Status == MembershipStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.Status, MembershipStatus.Cancelled)
                .SetProperty(m => m.IsActive, false)
                .SetProperty(m => m.UpdatedAt, (DateTimeOffset?)now), cancellationToken);

    public Task<Guid?> GetWorkspaceIdOfOwnAsync(Guid membershipId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.Id == membershipId && m.UserId == userId)
            .Select(m => (Guid?)m.WorkspaceId)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<DirectoryRequestCounts> GetDirectoryRequestCountsAsync(
        Guid userId, Guid workspaceId, DateTimeOffset recentSince, DateTimeOffset rejectedSince, CancellationToken cancellationToken = default)
    {
        var mine = dbContext.WorkspaceMemberships.AsNoTracking().Where(m => m.UserId == userId);
        var directory = mine.Where(m => m.JoinSource == JoinSource.Directory);
        return new DirectoryRequestCounts(
            await directory.CountAsync(m => m.JoinedAt > recentSince, cancellationToken),
            // Any rejection by this gym counts, a rejected code join too.
            await mine.AnyAsync(m => m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Rejected && m.ApprovedAt > rejectedSince, cancellationToken),
            await directory.CountAsync(m => m.Status == MembershipStatus.Pending, cancellationToken));
    }

    public async Task<MembershipEndResult> EndActiveMembershipAsync(
        Guid workspaceId, Guid userId, DateTimeOffset now, bool hideContent, bool byMember, CancellationToken cancellationToken = default)
    {
        // One lock per gym, held until the transaction ends: the "last Admin" check below then sees every earlier removal.
        var lockKey = $"gym-members:{workspaceId}";
        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", cancellationToken);

        var target = await dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.Status == MembershipStatus.Active)
            .Select(m => new { m.Role.Level }).FirstOrDefaultAsync(cancellationToken);
        if (target is null)
            return MembershipEndResult.NotActive;
        if (target.Level <= 1 && !await dbContext.WorkspaceMemberships.AnyAsync(m =>
                m.WorkspaceId == workspaceId && m.UserId != userId && m.Status == MembershipStatus.Active && m.IsActive && m.Role.Level <= 1,
                cancellationToken))
            return MembershipEndResult.LastAdmin;

        var changed = await dbContext.WorkspaceMemberships
            .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.Status == MembershipStatus.Active)
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.Status, MembershipStatus.Left)
                .SetProperty(m => m.IsActive, false)
                .SetProperty(m => m.LeftAt, (DateTimeOffset?)now)
                .SetProperty(m => m.ContentHiddenAt, m => hideContent ? (DateTimeOffset?)now : m.ContentHiddenAt)
                // Which side asked for the content to be hidden (er-diagrams.md).
                .SetProperty(m => m.HideRequestedByMember, m => m.HideRequestedByMember || (hideContent && byMember))
                .SetProperty(m => m.HideRequestedByGym, m => m.HideRequestedByGym || (hideContent && !byMember))
                .SetProperty(m => m.UpdatedAt, (DateTimeOffset?)now), cancellationToken);
        return changed == 0 ? MembershipEndResult.NotActive : MembershipEndResult.Ended;
    }

    public async Task<bool> IsActiveMemberLockedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        var active = MembershipStatus.Active.ToString();
        var rows = await dbContext.Database
            .SqlQuery<int>($"SELECT 1 AS \"Value\" FROM \"WorkspaceMemberships\" WHERE \"WorkspaceId\" = {workspaceId} AND \"UserId\" = {userId} AND \"Status\" = {active} FOR SHARE")
            .ToListAsync(cancellationToken);
        return rows.Count > 0;
    }
}
