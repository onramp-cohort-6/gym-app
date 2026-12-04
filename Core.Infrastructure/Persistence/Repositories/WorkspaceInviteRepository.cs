using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class WorkspaceInviteRepository(
    CoreDbContext dbContext,
    ILogger<WorkspaceInviteRepository> logger) : IWorkspaceInviteRepository
{
    public async Task<WorkspaceInvite?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceInvites
                .Include(i => i.Workspace)
                .Include(i => i.Role)
                .FirstOrDefaultAsync(i => i.TokenHash == tokenHash, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceInviteRepository), nameof(GetByTokenHashAsync));
            throw;
        }
    }

    public async Task<bool> TryClaimAsync(Guid inviteId, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            var claimed = await dbContext.WorkspaceInvites
                .Where(i => i.Id == inviteId && i.AcceptedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.AcceptedAt, (DateTimeOffset?)now), cancellationToken);
            return claimed == 1;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. InviteId={InviteId}", nameof(WorkspaceInviteRepository), nameof(TryClaimAsync), inviteId);
            throw;
        }
    }

    public async Task ReleaseClaimAsync(Guid inviteId, CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.WorkspaceInvites
                .Where(i => i.Id == inviteId)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.AcceptedAt, (DateTimeOffset?)null), cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. InviteId={InviteId}", nameof(WorkspaceInviteRepository), nameof(ReleaseClaimAsync), inviteId);
        }
    }

    public async Task<DateTimeOffset?> GetLatestCreatedAtAsync(Guid workspaceId, string email, CancellationToken cancellationToken = default)
    {
        try
        {
            var normalized = email.Trim().ToLower();
            return await dbContext.WorkspaceInvites
                .AsNoTracking()
                .Where(i => i.WorkspaceId == workspaceId && i.Email.ToLower() == normalized)
                .OrderByDescending(i => i.CreatedAt)
                .Select(i => (DateTimeOffset?)i.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceInviteRepository), nameof(GetLatestCreatedAtAsync));
            throw;
        }
    }

    public async Task<WorkspaceInvite?> GetByIdAsync(Guid workspaceId, Guid inviteId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.WorkspaceInvites
                .Include(i => i.Workspace)
                .Include(i => i.Role)
                .FirstOrDefaultAsync(i => i.Id == inviteId && i.WorkspaceId == workspaceId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceInviteRepository), nameof(GetByIdAsync), workspaceId);
            throw;
        }
    }

    public async Task<(List<WorkspaceInvite> Items, int TotalCount)> ListOpenPagedByWorkspaceAsync(
        Guid workspaceId, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.WorkspaceInvites
                .AsNoTracking()
                .Where(i => i.WorkspaceId == workspaceId && i.AcceptedAt == null);

            var total = await query.CountAsync(cancellationToken);
            var items = await query
                .Include(i => i.Role)
                .OrderByDescending(i => i.CreatedAt)
                .ThenBy(i => i.Id)
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceInviteRepository), nameof(ListOpenPagedByWorkspaceAsync), workspaceId);
            throw;
        }
    }

    public void Remove(WorkspaceInvite invite)
    {
        try
        {
            dbContext.WorkspaceInvites.Remove(invite);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. InviteId={InviteId}", nameof(WorkspaceInviteRepository), nameof(Remove), invite.Id);
            throw;
        }
    }

    public void Add(WorkspaceInvite invite)
    {
        try
        {
            dbContext.WorkspaceInvites.Add(invite);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(WorkspaceInviteRepository), nameof(Add), invite.WorkspaceId);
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
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(WorkspaceInviteRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
