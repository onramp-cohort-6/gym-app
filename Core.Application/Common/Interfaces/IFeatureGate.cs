namespace Core.Application.Common.Interfaces;

/// <summary>
/// The one place that answers "may this user use this feature in this organisation?".
/// A feature is usable only when it is on at platform, organisation and membership level.
/// Unknown keys and inactive or missing memberships are never enabled (fail closed).
/// </summary>
public interface IFeatureGate
{
    Task<bool> IsEnabledAsync(string key, Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>Platform level only (no user or organisation): for anonymous requests such as sign-up. Unknown keys are off.</summary>
    Task<bool> IsPlatformEnabledAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Platform and organisation level only, for jobs that work for a gym with no user. Unknown keys are off.</summary>
    Task<bool> IsWorkspaceEnabledAsync(string key, Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>All registry keys that are usable for this user in this organisation.</summary>
    Task<IReadOnlyList<string>> GetEnabledKeysAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken = default);
}
