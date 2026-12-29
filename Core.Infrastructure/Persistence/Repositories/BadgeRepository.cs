using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Challenges;
using Core.Domain.CheckIns;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Badge reads and the award write (M4.7-B). Gym-scoped tables are filtered by the tenant scope and by the gym id passed in.</summary>
public sealed class BadgeRepository(CoreDbContext dbContext) : IBadgeRepository
{
    public async Task<IReadOnlyList<Badge>> ListBadgesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Badges.AsNoTracking().OrderBy(b => b.Id).ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetEarnedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.UserBadges.AsNoTracking().Where(b => b.WorkspaceId == workspaceId && b.UserId == userId)
            .ToDictionaryAsync(b => b.BadgeId, b => b.AwardedAt, cancellationToken);

    public async Task<BadgeFacts> GetFactsAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        var accepted = dbContext.CheckIns.AsNoTracking().Where(c => c.WorkspaceId == workspaceId && c.Status == CheckInStatus.Accepted);
        var mine = accepted.Where(c => c.UserId == userId);

        var checkIns = await mine.CountAsync(cancellationToken);
        var streak = await dbContext.MemberPoints.AsNoTracking().Where(m => m.WorkspaceId == workspaceId && m.UserId == userId)
            .Select(m => m.StreakWeeks).FirstOrDefaultAsync(cancellationToken);

        // Comeback: some accepted check-in came 14 or more days after the one before it (the same rule as the Comeback14 points).
        var comeback = await mine.AnyAsync(c =>
            mine.Where(p => p.LocalDate < c.LocalDate).Max(p => (DateOnly?)p.LocalDate) <= c.LocalDate.AddDays(-14), cancellationToken);

        // Recruiter: an Active member who joined with my code and checked in within 30 days of being approved (or joining, with no approval step).
        var referrals = await dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.ReferredByUserId == userId && m.Status == MembershipStatus.Active && m.IsActive)
            .Where(m => accepted.Any(c => c.UserId == m.UserId && c.CheckedInAt <= (m.ApprovedAt ?? m.JoinedAt).AddDays(BadgeRules.RecruiterWindowDays)))
            .CountAsync(cancellationToken);

        var finished = dbContext.ChallengeParticipants.AsNoTracking()
            .Where(p => p.WorkspaceId == workspaceId && p.UserId == userId
                && dbContext.Challenges.Any(ch => ch.Id == p.ChallengeId && ch.Status == ChallengeStatus.Ended));
        var finishedCount = await finished.CountAsync(cancellationToken);
        var podium = await finished.CountAsync(p => p.FinalRank != null && p.FinalRank >= 1 && p.FinalRank <= 3, cancellationToken);

        return new BadgeFacts(checkIns, streak, comeback, BuddyDays: 0, referrals, finishedCount, podium);
    }

    public async Task<bool> TryAwardAsync(Guid workspaceId, Guid userId, Guid badgeId, DateTimeOffset awardedAt, CancellationToken cancellationToken = default)
    {
        var row = new UserBadge { Id = Guid.NewGuid(), WorkspaceId = workspaceId, UserId = userId, BadgeId = badgeId, AwardedAt = awardedAt };
        dbContext.UserBadges.Add(row);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(row).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<IReadOnlyList<Guid>> ListActiveMemberIdsAsync(Guid workspaceId, CancellationToken cancellationToken = default) =>
        await dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.Status == MembershipStatus.Active && m.IsActive && m.User.IsActive && !m.User.IsDeleted)
            .Select(m => m.UserId).Distinct().ToListAsync(cancellationToken);
}
