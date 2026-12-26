using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Identity;

/// <summary>
/// Single place that mints an access token + refresh-token row for a user. Shared by every
/// flow that ends in "the caller is now logged in" (password login, refresh rotation, 2FA
/// verification, workspace switching) so they can't drift on how a refresh-token row gets
/// populated.
/// Claims come from the caller's <see cref="WorkspaceMembership"/> for the passed workspace —
/// never from <c>User.WorkspaceId</c>/<c>User.RoleId</c> — and the new refresh-token row records
/// the workspace in <c>RefreshToken.CurrentWorkspaceId</c> so the next rotation stays scoped
/// to the same workspace.
/// </summary>
public sealed class TokenIssuanceService(
    IUserRepository userRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    IJwtTokenProvider jwtTokenProvider,
    IRefreshTokenGenerator refreshTokenGenerator,
    ITokenHasher tokenHasher,
    IRefreshTokenRepository refreshTokenRepository) : ITokenIssuanceService
{
    public async Task<AuthTokenResponse> IssueAsync(
        User user,
        Guid workspaceId,
        Guid? sessionId = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        var effectiveSessionId = sessionId ?? Guid.NewGuid();

        var membership = await workspaceMembershipRepository.GetAsync(user.Id, workspaceId, cancellationToken)
            ?? throw new InvalidOperationException(
                $"No membership for UserId={user.Id} in WorkspaceId={workspaceId} — callers must resolve a usable workspace first.");

        var permissions = user.IsPlatformAdmin
            ? PermissionCatalog.All.Select(p => p.Name).ToList()
            : GymPermissionRule.Apply(
                await userRepository.GetPermissionNamesByRoleIdAsync(membership.RoleId, cancellationToken),
                membership.Workspace);

        var mustChangePassword = PasswordChangeRule.IsRequired(
            user.MustChangePassword, user.PasswordChangedAt,
            membership.Workspace.Kind, membership.Workspace.PasswordChangeRequiredSince);

        var accessToken = jwtTokenProvider.GenerateToken(
            user.Id,
            user.Email,
            permissions,
            effectiveSessionId,
            workspaceId,
            membership.Role.Level,
            user.IsPlatformAdmin,
            user.MustChangeCredentials,
            mustChangePassword);

        var refreshToken = refreshTokenGenerator.GenerateToken();
        var refreshTokenHash = tokenHasher.Hash(refreshToken);

        refreshTokenRepository.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            SessionId = effectiveSessionId,
            CurrentWorkspaceId = workspaceId,
            TokenHash = refreshTokenHash,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
        });

        return new AuthTokenResponse(
            accessToken,
            refreshToken,
            MustChangeCredentials: user.MustChangeCredentials,
            MustChangePassword: mustChangePassword);
    }
}
