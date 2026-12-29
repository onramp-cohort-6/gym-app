using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class MemberProfileRepository(CoreDbContext dbContext) : IMemberProfileRepository
{
    public Task<MemberProfile?> GetAsync(Guid membershipId, CancellationToken cancellationToken = default)
        => dbContext.MemberProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.WorkspaceMembershipId == membershipId, cancellationToken);

    public async Task<MemberProfile> GetOrCreateAsync(Guid membershipId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.MemberProfiles
            .FirstOrDefaultAsync(p => p.WorkspaceMembershipId == membershipId, cancellationToken);
        if (existing is not null)
            return existing;

        var profile = new MemberProfile { WorkspaceMembershipId = membershipId, WorkspaceId = workspaceId };
        dbContext.MemberProfiles.Add(profile);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return profile;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request created it between the read and the insert.
            dbContext.Entry(profile).State = EntityState.Detached;
            return await dbContext.MemberProfiles.FirstAsync(p => p.WorkspaceMembershipId == membershipId, cancellationToken);
        }
    }

    public async Task<string?> TrySetInviteCodeAsync(Guid membershipId, string candidate, CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.MemberProfiles
                .Where(p => p.WorkspaceMembershipId == membershipId && p.InviteCode == null)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.InviteCode, candidate), cancellationToken);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // The code is unique across all gyms; the index refused one that is taken.
            return null;
        }

        return await dbContext.MemberProfiles.AsNoTracking()
            .Where(p => p.WorkspaceMembershipId == membershipId)
            .Select(p => p.InviteCode)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PublicMemberRecord?> GetPublicAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        // The membership is not gym scoped, so the workspace filter on it keeps another gym's person out; the profile, points and
        // badges are, and follow the session gym.
        var row = await dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.UserId == userId && m.Status == MembershipStatus.Active)
            .Select(m => new
            {
                m.UserId, m.User.FirstName, m.User.LastName, m.User.Username, AvatarUrl = m.User.ProfilePicUrl,
                Profile = dbContext.MemberProfiles.Where(p => p.WorkspaceMembershipId == m.Id)
                    .Select(p => new { p.Bio, p.Goals, p.ExperienceLevel, p.PreferredTimes, p.LookingForPartner }).FirstOrDefault(),
                Level = dbContext.MemberPoints.Where(p => p.UserId == m.UserId && p.WorkspaceId == m.WorkspaceId)
                    .Select(p => (int?)p.LevelNumber).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
            return null;

        var badges = await (
            from ub in dbContext.UserBadges.AsNoTracking()
            where ub.UserId == userId && ub.WorkspaceId == workspaceId
            join b in dbContext.Badges on ub.BadgeId equals b.Id
            orderby ub.AwardedAt descending, b.Code
            select new PublicBadgeRecord(b.Code, b.Name, b.IconKey, ub.AwardedAt)).ToListAsync(cancellationToken);

        return new PublicMemberRecord(
            row.UserId, row.FirstName, row.LastName, row.Username, row.AvatarUrl, row.Profile?.Bio, row.Profile?.Goals,
            row.Profile?.ExperienceLevel, row.Profile?.PreferredTimes, row.Profile?.LookingForPartner ?? false, row.Level ?? 1, badges);
    }
}
