using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;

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
}
