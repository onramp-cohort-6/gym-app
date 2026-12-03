namespace Core.Application.Common.Interfaces;

/// <summary>Why an API key was refused. Logged server-side only — the caller always gets one generic 401.</summary>
public enum ApiKeyDenial
{
    Malformed,
    Unknown,
    Revoked,
    Expired,
    FeatureDisabled,
    CreatorUnavailable,
    WorkspaceUnavailable,
    NoPermissions,
}

/// <summary>What a valid key may do right now: the workspace it acts in and its effective permissions.</summary>
public sealed record ApiKeyAccess(
    Guid KeyId,
    Guid WorkspaceId,
    Guid CreatedByUserId,
    string Name,
    string Prefix,
    IReadOnlySet<string> Permissions,
    DateTimeOffset? ExpiresAt);

/// <summary>Either <see cref="Access"/> or a <see cref="Denial"/>; <see cref="KeyId"/> and <see cref="Prefix"/> (both non-secret) are set once the key was found, for logging.</summary>
public sealed record ApiKeyAuthResult(ApiKeyAccess? Access, ApiKeyDenial? Denial, Guid? KeyId = null, string? Prefix = null)
{
    public bool IsValid => Access is not null;
}

/// <summary>
/// The one place that decides whether an API key is usable and what it may do. A key is read from the database
/// on EVERY request (no cache), so revoking it, removing its creator from the workspace or suspending the
/// workspace takes effect on the very next call. Effective permissions are the key's scopes intersected with the
/// permissions its creator still holds in the workspace: a key can never exceed, or outlive, its creator's rights.
/// </summary>
public interface IApiKeyService
{
    /// <summary>Authenticates a presented key (parse, hash, look up, evaluate) and stamps last-used on success.</summary>
    Task<ApiKeyAuthResult> AuthenticateAsync(string presentedKey, string? ipAddress, CancellationToken cancellationToken = default);

    /// <summary>Re-evaluates an already-authenticated key by id (used when building the caller context).</summary>
    Task<ApiKeyAuthResult> ResolveAsync(Guid apiKeyId, CancellationToken cancellationToken = default);
}
