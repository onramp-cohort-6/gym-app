using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Gyms;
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

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
