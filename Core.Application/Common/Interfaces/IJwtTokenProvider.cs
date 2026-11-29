namespace Core.Application.Common.Interfaces;

public interface IJwtTokenProvider
{
    string GenerateToken(Guid userId, string? email, IList<string> permissions, Guid sessionId, Guid workspaceId, int roleLevel, bool isPlatformAdmin, bool mustChangeCredentials, bool mustChangePassword = false);

    /// <summary>
    /// A short-lived, non-refreshable access token for a support session (S6): the real user id as
    /// <c>sub</c>, the chosen role's permissions and level, NO platform-admin claim, plus
    /// <c>support_session</c> and <c>acting_role</c>.
    /// </summary>
    string GenerateSupportSessionToken(Guid userId, string? email, IList<string> permissions, Guid sessionId, Guid workspaceId, Guid actingRoleId, int roleLevel, TimeSpan lifetime);
}
