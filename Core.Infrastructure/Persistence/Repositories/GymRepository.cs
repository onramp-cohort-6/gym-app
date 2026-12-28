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

    public async Task<bool> JoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass("join code generation: codes are unique across all gyms");
        return await dbContext.GymSettings.AnyAsync(s => s.JoinCode == joinCode, cancellationToken);
    }

    public Task<GymSettings?> GetSettingsAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => dbContext.GymSettings.FirstOrDefaultAsync(s => s.WorkspaceId == workspaceId, cancellationToken);

    public Task<GymPolicies?> GetPoliciesAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => dbContext.GymPolicies.AsNoTracking().FirstOrDefaultAsync(p => p.WorkspaceId == workspaceId, cancellationToken);

    public void Add(GymSettings settings) => dbContext.GymSettings.Add(settings);

    public void Add(MemberProfile profile) => dbContext.MemberProfiles.Add(profile);

    public void Add(PointRule rule) => dbContext.PointRules.Add(rule);

    public void Add(KnowledgeDocument document) => dbContext.KnowledgeDocuments.Add(document);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
