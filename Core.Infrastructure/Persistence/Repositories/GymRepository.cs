using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Ai;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Points;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class GymRepository(CoreDbContext dbContext, ITenantScope tenantScope) : IGymRepository
{
    private const string JoinLookupReason = "join by code: the gym is unknown until the code is resolved";

    public async Task<GymSettings?> GetByJoinCodeAsync(string joinCode, CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass(JoinLookupReason);
        return await dbContext.GymSettings.AsNoTracking().FirstOrDefaultAsync(s => s.JoinCode == joinCode, cancellationToken);
    }

    private static readonly string[] ListingProperties =
    [
        nameof(GymSettings.IsListed), nameof(GymSettings.City), nameof(GymSettings.Area), nameof(GymSettings.ShowPhone),
        nameof(GymSettings.Description), nameof(GymSettings.Address), nameof(GymSettings.Latitude), nameof(GymSettings.Longitude),
    ];

    public async Task<JoinTarget?> FindJoinTargetAsync(string code, CancellationToken cancellationToken = default)
    {
        if (code.Length != MemberProfile.InviteCodeLength)
            return await GetByJoinCodeAsync(code, cancellationToken) is { } gym ? new JoinTarget(gym, null) : null;

        using var bypass = tenantScope.Bypass(JoinLookupReason);
        var referrer = await (
                from profile in dbContext.MemberProfiles
                join membership in dbContext.WorkspaceMemberships on profile.WorkspaceMembershipId equals membership.Id
                join user in dbContext.Users on membership.UserId equals user.Id
                where profile.InviteCode == code && membership.Status == MembershipStatus.Active && membership.IsActive
                      && user.IsActive && !user.IsDeleted
                select new { membership.WorkspaceId, membership.UserId })
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);
        if (referrer is null)
            return null;

        var settings = await dbContext.GymSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.WorkspaceId == referrer.WorkspaceId, cancellationToken);
        return settings is null ? null : new JoinTarget(settings, referrer.UserId);
    }

    public async Task<IReadOnlyDictionary<Guid, MemberNotificationSwitches>> GetNotificationSwitchesAsync(
        Guid workspaceId, IReadOnlyCollection<Guid> userIds, bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        // Notices also go out from jobs, where there is no session gym: the query names the gym itself and the bypass is logged.
        using var bypass = tenantScope.Bypass("gym notifier: notification switches of the recipients, read for the gym named in the call");
        var rows = await dbContext.WorkspaceMemberships.AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && (includeInactive || m.IsActive) && userIds.Contains(m.UserId))
            .GroupJoin(dbContext.MemberProfiles.AsNoTracking(), m => m.Id, p => p.WorkspaceMembershipId, (m, profiles) => new { m.UserId, Profiles = profiles })
            .SelectMany(x => x.Profiles.DefaultIfEmpty(), (x, p) => new { x.UserId, Push = p == null || p.PushEnabled, InApp = p == null || p.InAppEnabled })
            .ToListAsync(cancellationToken);
        return rows.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => new MemberNotificationSwitches(g.First().Push, g.First().InApp));
    }

    public async Task<IReadOnlyList<Guid>> GetActiveMemberIdsWithPermissionAsync(
        Guid workspaceId, string permissionName, CancellationToken cancellationToken = default)
    {
        // GymBlocks is gym-owned and the caller need not be in this gym: the query names the gym itself.
        using var bypass = tenantScope.Bypass("join notice: the staff of the gym being asked, without its blocked people");
        return await dbContext.WorkspaceMemberships
            .AsNoTracking()
            .Where(m => m.WorkspaceId == workspaceId && m.IsActive && m.Status == MembershipStatus.Active
                && m.User.IsActive && !m.User.IsDeleted
                && m.Role.RolePermissions.Any(rp => rp.Permission.Name == permissionName)
                && !dbContext.GymBlocks.Any(b => b.WorkspaceId == workspaceId && b.UserId == m.UserId))
            .Select(m => m.UserId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> JoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass("join code generation: codes are unique across all gyms");
        return await dbContext.GymSettings.AnyAsync(s => s.JoinCode == joinCode, cancellationToken);
    }

    public Task<GymSettings?> GetSettingsAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => dbContext.GymSettings.FirstOrDefaultAsync(s => s.WorkspaceId == workspaceId, cancellationToken);

    public Task<GymPolicies?> GetPoliciesAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => dbContext.GymPolicies.AsNoTracking().FirstOrDefaultAsync(p => p.WorkspaceId == workspaceId, cancellationToken);

    public async Task<IReadOnlyList<GymOpeningHours>> GetOpeningHoursAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => await dbContext.GymOpeningHours.AsNoTracking().Where(h => h.WorkspaceId == workspaceId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetAmenityCodesAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => await dbContext.GymAmenities.AsNoTracking().Where(a => a.WorkspaceId == workspaceId).Select(a => a.Code).ToListAsync(cancellationToken);

    public async Task SaveListingAsync(GymSettings settings, IReadOnlyList<GymOpeningHours> hours, IReadOnlyList<GymAmenity> amenities,
        CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            // Two saves of one gym would both delete the old rows and both insert the new ones.
            var key = $"gym-listing:{settings.WorkspaceId}";
            await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);

            // The settings row was read before the lock and EF would write only what changed from that read, so two saves could
            // leave a mix of both. Only the listing columns are forced: the rest of the row belongs to other routes.
            var entry = dbContext.Entry(settings);
            if (entry.State != EntityState.Added)
            {
                foreach (var property in ListingProperties)
                    entry.Property(property).IsModified = true;
            }

            await dbContext.GymOpeningHours.Where(h => h.WorkspaceId == settings.WorkspaceId).ExecuteDeleteAsync(cancellationToken);
            await dbContext.GymAmenities.Where(a => a.WorkspaceId == settings.WorkspaceId).ExecuteDeleteAsync(cancellationToken);
            dbContext.GymOpeningHours.AddRange(hours);
            dbContext.GymAmenities.AddRange(amenities);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    public void Add(GymSettings settings) => dbContext.GymSettings.Add(settings);

    public void Add(MemberProfile profile) => dbContext.MemberProfiles.Add(profile);

    public void Add(PointRule rule) => dbContext.PointRules.Add(rule);

    public void Add(KnowledgeDocument document) => dbContext.KnowledgeDocuments.Add(document);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    public async Task<bool> TrySaveNewSettingsAsync(GymSettings settings, CancellationToken cancellationToken = default)
    {
        dbContext.GymSettings.Add(settings);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(settings).State = EntityState.Detached;
            return false;
        }
    }
}
