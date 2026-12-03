using Core.Application.Common.Features;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.ApiKeys;
using Core.Domain.Identity;

namespace Core.Infrastructure.Identity;

/// <summary>
/// Decides whether a workspace API key may be used right now and what it may do (see <see cref="IApiKeyService"/>).
/// Everything is read live from the database on every call — there is deliberately no cache, so a revoked key,
/// a creator who left the workspace, a suspended workspace or a switched-off feature stops the key on the next request.
/// </summary>
public sealed class ApiKeyService(
    IApiKeyRepository apiKeyRepository,
    IUserRepository userRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IFeatureGate featureGate,
    ITokenHasher tokenHasher) : IApiKeyService
{
    /// <summary>Last-used is written at most this often per key.</summary>
    private static readonly TimeSpan LastUsedInterval = TimeSpan.FromMinutes(1);

    public async Task<ApiKeyAuthResult> AuthenticateAsync(string presentedKey, string? ipAddress, CancellationToken cancellationToken = default)
    {
        if (!ApiKeyFormat.IsWellFormed(presentedKey))
            return new ApiKeyAuthResult(null, ApiKeyDenial.Malformed);

        var key = await apiKeyRepository.GetByHashAsync(tokenHasher.Hash(presentedKey), cancellationToken);
        if (key is null)
            return new ApiKeyAuthResult(null, ApiKeyDenial.Unknown, Prefix: ApiKeyFormat.PrefixOf(presentedKey));

        var result = await EvaluateAsync(key, cancellationToken);
        if (result.IsValid)
        {
            await apiKeyRepository.TouchLastUsedAsync(key.Id, DateTimeOffset.UtcNow, ipAddress, LastUsedInterval, cancellationToken);
        }

        return result;
    }

    public async Task<ApiKeyAuthResult> ResolveAsync(Guid apiKeyId, CancellationToken cancellationToken = default)
    {
        var key = await apiKeyRepository.GetByIdAsync(apiKeyId, cancellationToken);
        return key is null
            ? new ApiKeyAuthResult(null, ApiKeyDenial.Unknown, KeyId: apiKeyId)
            : await EvaluateAsync(key, cancellationToken);
    }

    private async Task<ApiKeyAuthResult> EvaluateAsync(ApiKey key, CancellationToken cancellationToken)
    {
        ApiKeyAuthResult Deny(ApiKeyDenial reason) => new(null, reason, key.Id, key.Prefix);

        var now = DateTimeOffset.UtcNow;
        if (key.IsRevoked) return Deny(ApiKeyDenial.Revoked);
        if (key.IsExpired(now)) return Deny(ApiKeyDenial.Expired);
        if (!key.Workspace.IsUsable) return Deny(ApiKeyDenial.WorkspaceUnavailable);

        var creator = await userRepository.GetIdentityAsync(key.CreatedByUserId, cancellationToken);
        if (creator is null || creator.IsDeleted || !creator.IsActive) return Deny(ApiKeyDenial.CreatorUnavailable);

        var membership = await workspaceMembershipRepository.GetAsync(creator.Id, key.WorkspaceId, cancellationToken);
        if (membership is not { IsActive: true }) return Deny(ApiKeyDenial.CreatorUnavailable);

        if (!await featureGate.IsEnabledAsync(FeatureRegistry.Keys.ApiKeys, creator.Id, key.WorkspaceId, cancellationToken))
            return Deny(ApiKeyDenial.FeatureDisabled);

        // What the creator still holds in this workspace (platform admins hold the whole catalog).
        var creatorPermissions = (await userRepository.GetPermissionNamesByRoleIdAsync(membership.RoleId, cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (creator.IsPlatformAdmin)
            creatorPermissions.UnionWith(PermissionCatalog.All.Select(p => p.Name));

        // key scopes ∩ the API-key allow-list ∩ the creator's current permissions
        var effective = key.ScopeList
            .Where(scope => ApiKeyScopes.IsAllowed(scope) && creatorPermissions.Contains(scope))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (effective.Count == 0) return Deny(ApiKeyDenial.NoPermissions);

        return new ApiKeyAuthResult(
            new ApiKeyAccess(key.Id, key.WorkspaceId, creator.Id, key.Name, key.Prefix, effective, key.ExpiresAt),
            null, key.Id, key.Prefix);
    }
}
