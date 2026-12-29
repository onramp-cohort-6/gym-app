using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Subject to the tenancy filter; the gym id is also passed so a job could use it too.</summary>
public sealed class LeaderboardRepository(CoreDbContext dbContext) : ILeaderboardRepository
{
    private sealed class Scored
    {
        public Guid UserId { get; init; }
        public int Points { get; init; }
    }

    public async Task<List<LeaderboardRow>> GetTopAsync(Guid workspaceId, LeaderboardWindow window, int take, CancellationToken cancellationToken = default)
    {
        // Highest points first; the user id breaks a tie only so the page is stable, it never changes a rank.
        var top = await Ranked(workspaceId, window).OrderByDescending(s => s.Points).ThenBy(s => s.UserId).Take(take).ToListAsync(cancellationToken);
        if (top.Count == 0)
            return [];

        var ids = top.Select(s => s.UserId).ToList();
        var people = await dbContext.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl }).ToDictionaryAsync(u => u.Id, cancellationToken);
        var levels = await dbContext.MemberPoints.AsNoTracking().Where(m => m.WorkspaceId == workspaceId && ids.Contains(m.UserId))
            .Select(m => new { m.UserId, m.LevelNumber }).ToDictionaryAsync(m => m.UserId, m => m.LevelNumber, cancellationToken);

        var rows = new List<LeaderboardRow>(top.Count);
        var rank = 0;
        for (var i = 0; i < top.Count; i++)
        {
            // Equal points share the rank of the first of them; the next different score takes its own position (1, 1, 3).
            if (i == 0 || top[i].Points != top[i - 1].Points)
                rank = i + 1;
            var p = people[top[i].UserId];
            rows.Add(new LeaderboardRow(rank, p.Id, p.FirstName, p.LastName, p.Username, p.ProfilePicUrl,
                levels.GetValueOrDefault(top[i].UserId, 1), top[i].Points));
        }
        return rows;
    }

    public async Task<LeaderboardStanding> GetStandingAsync(Guid workspaceId, Guid userId, LeaderboardWindow window, CancellationToken cancellationToken = default)
    {
        var hidden = await dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.Status == MembershipStatus.Active && m.IsActive)
            .Select(m => m.RoleId != GymRoles.MemberId
                || dbContext.MemberProfiles.Any(p => p.WorkspaceMembershipId == m.Id && !p.ShowOnLeaderboard))
            .FirstOrDefaultAsync(cancellationToken);

        var points = window.StartUtc is null
            ? await dbContext.MemberPoints.AsNoTracking().Where(m => m.WorkspaceId == workspaceId && m.UserId == userId)
                .Select(m => m.LifetimePoints).FirstOrDefaultAsync(cancellationToken)
            : await Earned(workspaceId, window).Where(t => t.UserId == userId).SumAsync(t => (int?)t.Points, cancellationToken) ?? 0;

        if (hidden || points <= 0)
            return new LeaderboardStanding(null, points, hidden);

        // Rank = 1 + the ranked members with more points, so equal points share a place.
        var ahead = await Ranked(workspaceId, window).CountAsync(s => s.Points > points, cancellationToken);
        return new LeaderboardStanding(ahead + 1, points, false);
    }

    /// <summary>Ranked members with their points in the window: members only, active (membership and account), not opted out, more than 0 points.</summary>
    private IQueryable<Scored> Ranked(Guid workspaceId, LeaderboardWindow window)
    {
        var eligible = dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Active && m.IsActive && m.RoleId == GymRoles.MemberId)
            // Deleting or deactivating an account leaves the membership Active, so the account itself is checked too.
            .Where(m => m.User.IsActive && !m.User.IsDeleted)
            .Where(m => !dbContext.MemberProfiles.Any(p => p.WorkspaceMembershipId == m.Id && !p.ShowOnLeaderboard))
            .Select(m => m.UserId);

        IQueryable<Scored> scored = window.StartUtc is null
            ? dbContext.MemberPoints.AsNoTracking().Where(m => m.WorkspaceId == workspaceId)
                .Join(eligible, m => m.UserId, userId => userId, (m, _) => new Scored { UserId = m.UserId, Points = m.LifetimePoints })
            : Earned(workspaceId, window).Join(eligible, t => t.UserId, userId => userId, (t, userId) => new { userId, t.Points })
                .GroupBy(x => x.userId).Select(g => new Scored { UserId = g.Key, Points = g.Sum(x => x.Points) });
        return scored.Where(s => s.Points > 0);
    }

    /// <summary>Points earned in the window: positive rows, without shop refunds (those give back spent points, they are not earned).</summary>
    private IQueryable<PointTransaction> Earned(Guid workspaceId, LeaderboardWindow window) =>
        dbContext.PointTransactions.AsNoTracking().Where(t => t.WorkspaceId == workspaceId && t.Points > 0
            && t.Reason != PointReason.ShopRefund && t.OccurredAt >= window.StartUtc && t.OccurredAt < window.EndUtc);
}
