using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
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
