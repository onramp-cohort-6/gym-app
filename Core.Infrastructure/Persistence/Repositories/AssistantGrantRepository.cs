using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class AssistantGrantRepository(CoreDbContext db) : IAssistantGrantRepository
{
    public Task<bool> HasGrantAsync(Guid userId, Guid workspaceId, Guid roleId, CancellationToken cancellationToken = default) =>
        db.AssistantGrants.AsNoTracking()
            .AnyAsync(g => g.UserId == userId && g.WorkspaceId == workspaceId && g.RoleId == roleId, cancellationToken);

    public Task<bool> HasGrantOverMemberAsync(Guid assistantId, Guid targetUserId, CancellationToken cancellationToken = default) =>
        db.AssistantGrants.AsNoTracking().AnyAsync(g =>
            g.UserId == assistantId &&
            db.WorkspaceMemberships.Any(m => m.UserId == targetUserId && m.WorkspaceId == g.WorkspaceId && m.IsActive),
            cancellationToken);

    public async Task ReplaceForUserAsync(Guid userId, IReadOnlyCollection<(Guid WorkspaceId, Guid RoleId)> grants, CancellationToken cancellationToken = default)
    {
        var existing = await db.AssistantGrants.Where(g => g.UserId == userId).ToListAsync(cancellationToken);
        db.AssistantGrants.RemoveRange(existing);
        foreach (var (workspaceId, roleId) in grants.Distinct())
            db.AssistantGrants.Add(new AssistantGrant { Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId, RoleId = roleId });
    }

    public async Task<List<AssistantSummaryRow>> ListAsync(int max, CancellationToken cancellationToken = default)
    {
        var users = await db.Users.AsNoTracking()
            .Where(u => u.IsAssistant && !u.IsDeleted)
            .OrderBy(u => u.CreatedAt)
            .Take(max)
            .Select(u => new { u.Id, u.Email, u.Username, u.FirstName, u.LastName, u.IsActive })
            .ToListAsync(cancellationToken);
        var ids = users.Select(u => u.Id).ToList();
        var grants = await db.AssistantGrants.AsNoTracking()
            .Where(g => ids.Contains(g.UserId))
            .Select(g => new { g.UserId, g.WorkspaceId, WorkspaceName = g.Workspace.Name, g.RoleId, RoleName = g.Role.Name })
            .ToListAsync(cancellationToken);
        return users.Select(u => new AssistantSummaryRow(
            u.Id, u.Email, u.Username, u.FirstName, u.LastName, u.IsActive,
            grants.Where(g => g.UserId == u.Id)
                .Select(g => new AssistantGrantRow(g.WorkspaceId, g.WorkspaceName, g.RoleId, g.RoleName)).ToList())).ToList();
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}
