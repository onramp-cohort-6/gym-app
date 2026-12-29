using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Features;

namespace Core.Infrastructure.Services;

/// <summary>
/// Combines the platform, organisation and membership switches with <see cref="FeatureResolver"/>.
/// Inactive or missing memberships get no features (fail closed).
/// </summary>
public sealed class FeatureGate(
    IWorkspaceMembershipRepository memberships,
    IFeatureSwitchRepository switches) : IFeatureGate
{
    public async Task<bool> IsEnabledAsync(string key, Guid userId, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        if (!FeatureRegistry.IsKnown(key))
        {
            return false;
        }

        var enabled = await ResolveAsync([key], userId, workspaceId, cancellationToken);
        return enabled.Contains(key);
    }

    public async Task<bool> IsPlatformEnabledAsync(string key, CancellationToken cancellationToken = default)
    {
        if (!FeatureRegistry.IsKnown(key))
        {
            return false;
        }

        return await switches.GetPlatformSwitchAsync(key, cancellationToken) ?? true;
    }

    public async Task<bool> IsWorkspaceEnabledAsync(string key, Guid workspaceId, CancellationToken cancellationToken = default)
    {
        if (!FeatureRegistry.IsKnown(key))
        {
            return false;
        }

        var rows = await switches.GetApplicableAsync([key], workspaceId, Guid.Empty, cancellationToken);
        return FeatureResolver.Resolve(
            Find(rows, key, FeatureLevel.Platform, Guid.Empty), Find(rows, key, FeatureLevel.Organisation, workspaceId), null);
    }

    public Task<IReadOnlyList<string>> GetEnabledKeysAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default) =>
        ResolveAsync(FeatureRegistry.All.Select(f => f.Key).ToArray(), userId, workspaceId, cancellationToken);

    private async Task<IReadOnlyList<string>> ResolveAsync(
        string[] keys,
        Guid userId,
        Guid workspaceId,
        CancellationToken cancellationToken)
    {
        var membership = await memberships.GetAsync(userId, workspaceId, cancellationToken);
        if (membership is null || !membership.IsActive)
        {
            return [];
        }

        var rows = await switches.GetApplicableAsync(keys, workspaceId, membership.Id, cancellationToken);

        var result = new List<string>();
        foreach (var key in keys)
        {
            var platform = Find(rows, key, FeatureLevel.Platform, Guid.Empty);
            var organisation = Find(rows, key, FeatureLevel.Organisation, workspaceId);
            var membershipSwitch = Find(rows, key, FeatureLevel.Membership, membership.Id);

            if (FeatureResolver.Resolve(platform, organisation, membershipSwitch))
            {
                result.Add(key);
            }
        }

        return result;
    }

    private static bool? Find(IEnumerable<FeatureSwitch> rows, string key, FeatureLevel level, Guid scopeId) =>
        rows.FirstOrDefault(r => r.Key == key && r.Level == level && r.ScopeId == scopeId)?.Enabled;
}
