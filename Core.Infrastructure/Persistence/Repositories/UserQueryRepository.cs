using Core.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Users.Queries.GetUsers;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class UserQueryRepository(CoreDbContext dbContext, ILogger<UserQueryRepository> logger) : IUserQueryRepository
{
    public async Task<(List<UserListRow> Items, int TotalCount)> GetUsersInWorkspacesAsync(
        IReadOnlyCollection<Guid>? visibleWorkspaceIds,
        bool includeDeleted,
        int page,
        int pageSize,
        Guid? preferredWorkspaceId,
        Guid callerWorkspaceId,
        Guid? callerUserId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.Users
                .AsNoTracking()
                .Include(u => u.Addresses)
                .Include(u => u.SocialLinks)
                .Include(u => u.PhoneNumbers)
                // Three collection Includes in one paged query would multiply rows (cartesian).
                .AsSplitQuery()
                .Where(u => includeDeleted || !u.IsDeleted)
                // The every-user-has-a-workspace invariant (A4 backfills the historical
                // orphans): a membership-less user can't log in or appear in any member list.
                .Where(u => dbContext.WorkspaceMemberships.Any(m => m.UserId == u.Id && m.IsActive));

            // Membership-scoped visibility: a user is inside the scope when they hold an
            // active membership in at least one of the listed workspaces.
            if (visibleWorkspaceIds is not null && visibleWorkspaceIds.Count > 0)
                query = query.Where(u => dbContext.WorkspaceMemberships
                    .Any(m => m.UserId == u.Id && m.IsActive && visibleWorkspaceIds.Contains(m.WorkspaceId)));

            var totalCount = await query.CountAsync(cancellationToken);

            var users = await query
                .OrderBy(u => u.Email)
                .Skip(PageRequest.SkipFor(page, pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (await ToRowsAsync(users, preferredWorkspaceId, callerWorkspaceId, callerUserId, cancellationToken), totalCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Page={Page}, PageSize={PageSize}, IncludeDeleted={IncludeDeleted}", nameof(UserQueryRepository), nameof(GetUsersInWorkspacesAsync), page, pageSize, includeDeleted);
            throw;
        }
    }

    public async Task<(List<UserListRow> Items, int TotalCount)> GetUsersByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        bool includeDeleted,
        int page,
        int pageSize,
        Guid? preferredWorkspaceId,
        Guid callerWorkspaceId,
        Guid? callerUserId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = dbContext.Users
                .AsNoTracking()
                .Include(u => u.Addresses)
                .Include(u => u.SocialLinks)
                .Include(u => u.PhoneNumbers)
                .Where(u => userIds.Contains(u.Id))
                .Where(u => includeDeleted || !u.IsDeleted);

            var totalCount = await query.CountAsync(cancellationToken);

            var users = await query
                .OrderBy(u => u.Email)
                .Skip(PageRequest.SkipFor(page, pageSize))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (await ToRowsAsync(users, preferredWorkspaceId, callerWorkspaceId, callerUserId, cancellationToken), totalCount);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. Page={Page}, PageSize={PageSize}", nameof(UserQueryRepository), nameof(GetUsersByIdsAsync), page, pageSize);
            throw;
        }
    }

    public async Task<UserListRow?> GetUserByIdAsync(
        Guid userId,
        Guid? preferredWorkspaceId,
        Guid callerWorkspaceId,
        Guid? callerUserId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await dbContext.Users
                .AsNoTracking()
                .Include(u => u.Addresses)
                .Include(u => u.SocialLinks)
                .Include(u => u.PhoneNumbers)
                .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

            if (user is null) return null;
            var rows = await ToRowsAsync([user], preferredWorkspaceId, callerWorkspaceId, callerUserId, cancellationToken);
            return rows[0];
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(UserQueryRepository), nameof(GetUserByIdAsync), userId);
            throw;
        }
    }

    /// <summary>
    /// One batched membership query for the whole page — architect decision 1: each user's
    /// workspaceId/roleId/roleLevel come from the membership in the requested workspace
    /// (<paramref name="preferredWorkspaceId"/>), else the caller's current workspace,
    /// else the user's oldest active membership. workspaceCount counts all memberships.
    /// For a non-platform caller (<paramref name="callerUserId"/> set), candidates are first
    /// restricted to workspaces the caller also belongs to, so a row never exposes a workspace
    /// the caller isn't in; CallerRoleLevel carries the caller's level in the chosen workspace.
    /// </summary>
    private async Task<List<UserListRow>> ToRowsAsync(
        List<User> users,
        Guid? preferredWorkspaceId,
        Guid callerWorkspaceId,
        Guid? callerUserId,
        CancellationToken cancellationToken)
    {
        var userIds = users.Select(u => u.Id).ToList();
        var memberships = await dbContext.WorkspaceMemberships
            .AsNoTracking()
            .Include(m => m.Role)
            .Where(m => userIds.Contains(m.UserId) && m.IsActive)
            .ToListAsync(cancellationToken);

        var byUser = memberships
            .GroupBy(m => m.UserId)
            .ToDictionary(g => g.Key, g => g.ToList());

        List<WorkspaceMembership>? callerMemberships = null;
        if (callerUserId is not null)
        {
            callerMemberships = await dbContext.WorkspaceMemberships
                .AsNoTracking()
                .Include(m => m.Role)
                .Where(m => m.UserId == callerUserId && m.IsActive)
                .ToListAsync(cancellationToken);
        }
        var callerWorkspaceIds = callerMemberships?.Select(m => m.WorkspaceId).ToHashSet();

        return users.Select(u =>
        {
            byUser.TryGetValue(u.Id, out var ms);
            // Non-platform callers only ever see workspaces they share with the listed user.
            var candidates = callerWorkspaceIds is null
                ? ms
                : ms?.Where(m => callerWorkspaceIds.Contains(m.WorkspaceId)).ToList();
            var chosen =
                (preferredWorkspaceId is not null ? candidates?.FirstOrDefault(m => m.WorkspaceId == preferredWorkspaceId) : null)
                ?? candidates?.FirstOrDefault(m => m.WorkspaceId == callerWorkspaceId)
                ?? candidates?.OrderBy(m => m.JoinedAt).FirstOrDefault();
            var callerLevel = chosen is null ? (int?)null
                : callerMemberships?.FirstOrDefault(m => m.WorkspaceId == chosen.WorkspaceId)?.Role.Level;
            return ToRow(u, chosen, callerLevel, ms?.Count ?? 0);
        }).ToList();
    }

    private static UserListRow ToRow(User u, WorkspaceMembership? membership, int? callerRoleLevel, int workspaceCount) =>
        new(
            u.Id,
            u.Email,
            u.FirstName,
            u.LastName,
            membership?.RoleId ?? Guid.Empty,
            membership?.Role.Level ?? 0,
            callerRoleLevel,
            membership?.WorkspaceId,
            u.IsActive,
            u.IsDeleted,
            u.IsPlatformAdmin,
            workspaceCount,
            u.ProfilePicUrl,
            u.Username,
            u.DateOfBirth,
            u.Addresses.Select(a => new AddressResponse(a.Id, a.Label, a.Street, a.Floor, a.City, a.PostalCode, a.Country)).ToList(),
            u.SocialLinks.Select(s => new SocialLinkResponse(s.Id, s.Name, s.Link)).ToList(),
            u.PhoneNumbers.Select(p => new PhoneNumberResponse(p.Id, p.Name, p.DialCode, p.Number)).ToList());
}
