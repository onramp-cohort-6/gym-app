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
    bool IsSupportSession = false)
{
    /// <summary>False for a username-only user (S4b): they have no email to verify, notify or use for MFA.</summary>
    public bool HasEmail => !string.IsNullOrWhiteSpace(Email);
}
