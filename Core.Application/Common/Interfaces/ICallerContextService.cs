namespace Core.Application.Common.Interfaces;

public interface ICallerContextService
{
    Task<Result<CallerContext>> GetAsync(CancellationToken cancellationToken = default);
}

public sealed record CallerContext(
    Guid UserId,
    string? Email,
    bool IsPlatformAdmin,
    Guid WorkspaceId,
    Guid RoleId,
    int RoleLevel,
    IReadOnlySet<string> PermissionNames,
    Guid? SessionId,
    bool EmailVerified,
    bool MustChangeCredentials,
    bool MustChangePassword = false,
    bool IsAssistant = false,
    bool IsSupportSession = false,
    Guid? ApiKeyId = null)
{
    /// <summary>
    /// True when the request authenticated with a workspace API key (Phase 13), not a user session. Such a
    /// caller acts as the workspace with only the key's effective permissions: <see cref="UserId"/> is the
    /// key's creator (attribution only), <see cref="IsPlatformAdmin"/> is always false, <see cref="RoleLevel"/> is
    /// the least privileged value and there is no email, so no admin check, identity write or self-service
    /// handler can treat it as that user.
    /// </summary>
    public bool IsApiKey => ApiKeyId is not null;

    /// <summary>False for a username-only user (S4b): they have no email to verify, notify or use for MFA.</summary>
    public bool HasEmail => !string.IsNullOrWhiteSpace(Email);
}
