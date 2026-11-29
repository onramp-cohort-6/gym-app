using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// Issues a new access/refresh token pair for a user. Adds the new refresh token row via
/// <see cref="Repositories.IRefreshTokenRepository"/> but does not save — callers that need to
/// combine issuance with revoking another row (e.g. rotation) control the save transaction.
///
/// The caller passes the workspace the session is scoped to explicitly (chosen by the login
/// fallback rule, carried forward on refresh, or picked by switch-workspace); the service loads
/// the caller's <see cref="WorkspaceMembership"/> for it and mints claims from the membership's
/// role — <c>role_level</c>/<c>permission</c> come from the membership, never from a
/// column on <see cref="User"/> (the legacy mirrors were dropped in batch A5). The new
/// refresh token row records the workspace in <c>RefreshToken.CurrentWorkspaceId</c> so the next
/// rotation stays in the same workspace.
/// </summary>
public interface ITokenIssuanceService
{
    /// <param name="workspaceId">The workspace this session is scoped to; must be an active membership of <paramref name="user"/>.</param>
    /// <param name="sessionId">
    /// Pass the existing session's id when rotating a refresh token, so "current session"
    /// stays stable across the rotation. Omit (null) to start a brand-new session (login).
    /// </param>
    Task<AuthTokenResponse> IssueAsync(
        User user,
        Guid workspaceId,
        Guid? sessionId = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);
}
