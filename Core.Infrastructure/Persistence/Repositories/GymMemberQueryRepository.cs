using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.CheckIns;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class GymMemberQueryRepository(
    CoreDbContext dbContext,
    ILogger<GymMemberQueryRepository> logger) : IGymMemberQueryRepository
{
    public async Task<(List<GymMemberRecord> Items, int TotalCount)> ListAsync(
        Guid workspaceId, string? search, MembershipStatus status, string? roleName, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Where(m => m.WorkspaceId == workspaceId && m.Status == status);

            if (roleName is not null)
                query = query.Where(m => m.Role.Name.ToLower() == roleName.ToLower());

            if (search is not null)
            {
                var pattern = SearchPattern.Contains(search);
                query = query.Where(m =>
                    (m.User.FirstName != null && EF.Functions.ILike(m.User.FirstName, pattern, "\\"))
                    || (m.User.LastName != null && EF.Functions.ILike(m.User.LastName, pattern, "\\"))
                    || (m.User.FirstName != null && m.User.LastName != null && EF.Functions.ILike(m.User.FirstName + " " + m.User.LastName, pattern, "\\"))
                    || (m.User.Username != null && EF.Functions.ILike(m.User.Username, pattern, "\\"))
                    || dbContext.MemberProfiles.Any(p => p.WorkspaceMembershipId == m.Id && p.MemberNumber != null && EF.Functions.ILike(p.MemberNumber, pattern, "\\")));
            }

            var total = await query.CountAsync(cancellationToken);
            var items = await Project(query
                    .OrderBy(m => m.User.FirstName).ThenBy(m => m.User.LastName).ThenBy(m => m.UserId))
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(GymMemberQueryRepository), nameof(ListAsync), workspaceId);
            throw;
        }
    }

    public async Task<(List<JoinRequestRecord> Items, int TotalCount)> ListJoinRequestsAsync(
        Guid workspaceId, MembershipStatus status, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.WorkspaceMemberships.AsNoTracking()
                .Where(m => m.WorkspaceId == workspaceId && m.Status == status);
            var total = await query.CountAsync(cancellationToken);

            var ordered = status == MembershipStatus.Pending
                ? query.OrderBy(m => m.JoinedAt).ThenBy(m => m.Id)
                : query.OrderByDescending(m => m.ApprovedAt).ThenBy(m => m.Id);

            // Names of the referrer and the decider come from correlated subqueries, so the page is still one statement.
            var items = await ordered
                .Skip(page.Skip)
                .Take(page.PageSize)
                .Select(m => new JoinRequestRecord(
                    m.UserId, m.User.FirstName, m.User.LastName, m.User.Username, m.User.ProfilePicUrl, m.JoinedAt, m.Status,
                    dbContext.Users.Where(u => u.Id == m.ReferredByUserId).Select(u => ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim()).FirstOrDefault(),
                    m.ApprovedAt,
                    dbContext.Users.Where(u => u.Id == m.ApprovedByUserId).Select(u => ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim()).FirstOrDefault(),
                    dbContext.GymBlocks.Any(b => b.WorkspaceId == m.WorkspaceId && b.UserId == m.UserId)))
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId}", nameof(GymMemberQueryRepository), nameof(ListJoinRequestsAsync), workspaceId);
            throw;
        }
    }

    public async Task<GymMemberRecord?> GetAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            // A withdrawn request never made the person anyone to this gym, so it is not shown to staff.
            return await Project(dbContext.WorkspaceMemberships.AsNoTracking()
                .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.Status != MembershipStatus.Cancelled)
                // A user can hold old Rejected or Left rows next to the current one (ER v4.2): prefer Active, then
                // Pending, then the newest history row.
                .OrderBy(m => m.Status == MembershipStatus.Active ? 0 : m.Status == MembershipStatus.Pending ? 1 : 2)
                .ThenByDescending(m => m.JoinedAt))
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. WorkspaceId={WorkspaceId} UserId={UserId}", nameof(GymMemberQueryRepository), nameof(GetAsync), workspaceId, userId);
            throw;
        }
    }

    // MemberPoints, MemberProfiles and CheckIns are gym scoped (the session gym's tenant filter applies); the membership
    // is not, so the caller's WorkspaceId filter on it is what keeps another gym's rows out.
    private IQueryable<GymMemberRecord> Project(IQueryable<WorkspaceMembership> memberships) =>
        memberships.Select(m => new GymMemberRecord(
            m.UserId, m.User.FirstName, m.User.LastName, m.User.Username, m.User.ProfilePicUrl,
            dbContext.MemberProfiles.Where(p => p.WorkspaceMembershipId == m.Id).Select(p => p.MemberNumber).FirstOrDefault(),
            m.Role.Name, m.Status, m.JoinedAt,
            dbContext.MemberPoints.Where(p => p.UserId == m.UserId && p.WorkspaceId == m.WorkspaceId).Select(p => (int?)p.Balance).FirstOrDefault() ?? 0,
            dbContext.MemberPoints.Where(p => p.UserId == m.UserId && p.WorkspaceId == m.WorkspaceId).Select(p => (int?)p.LifetimePoints).FirstOrDefault() ?? 0,
            dbContext.MemberPoints.Where(p => p.UserId == m.UserId && p.WorkspaceId == m.WorkspaceId).Select(p => (int?)p.LevelNumber).FirstOrDefault() ?? 1,
            dbContext.CheckIns.Where(c => c.UserId == m.UserId && c.WorkspaceId == m.WorkspaceId && c.Status == CheckInStatus.Accepted)
                .Max(c => (DateTimeOffset?)c.CheckedInAt)));
}
