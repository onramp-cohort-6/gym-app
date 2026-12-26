using Core.Domain.Features;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IFeatureSwitchRepository
{
    /// <summary>
    /// Every explicit switch row for the given keys at the three levels that apply to one user in one
    /// organisation: the platform row (scope Guid.Empty), the organisation row and the membership row.
    /// Rows that do not exist are simply absent from the result (absence means inherit).
    /// </summary>
    Task<List<FeatureSwitch>> GetApplicableAsync(
        IReadOnlyCollection<string> keys,
        Guid workspaceId,
        Guid membershipId,
        CancellationToken cancellationToken = default);

    /// <summary>The platform-level value of one key (null = no row = inherit/on). Cached; used on hot paths.</summary>
    Task<bool?> GetPlatformSwitchAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Every explicit switch row at one level and scope (platform: Guid.Empty).</summary>
    Task<List<FeatureSwitch>> GetByLevelAsync(FeatureLevel level, Guid scopeId, CancellationToken cancellationToken = default);

    /// <summary>Removes the organisation row and every membership row of a workspace being deleted (their scope has no FK).</summary>
    Task RemoveForWorkspaceAsync(Guid workspaceId, IReadOnlyCollection<Guid> membershipIds, CancellationToken cancellationToken = default);

    /// <summary>Creates the row for (key, level, scope) only when none exists, so a value somebody set is never
    /// overwritten. Used by the startup seed.</summary>
    Task AddIfMissingAsync(string key, FeatureLevel level, Guid scopeId, bool enabled, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates the one row for (key, level, scope) and saves.</summary>
    Task SetAsync(string key, FeatureLevel level, Guid scopeId, bool enabled, CancellationToken cancellationToken = default);
}
