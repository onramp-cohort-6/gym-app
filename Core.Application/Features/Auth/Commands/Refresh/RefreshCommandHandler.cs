using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Auth.Queries.Login;

namespace Core.Application.Features.Auth.Commands.Refresh;

public sealed class RefreshCommandHandler(
    ITokenIssuanceService tokenIssuanceService,
    ITokenHasher tokenHasher,
    IRefreshTokenRepository refreshTokenRepository,
    ISessionWorkspaceResolver sessionWorkspaceResolver,
    ICurrentUserService currentUserService,
    ISecurityAlertDispatcher securityAlertDispatcher,
    ILogger<RefreshCommandHandler> logger) : IRequestHandler<RefreshCommand, Result<AuthTokenResponse>>
{
    public async Task<Result<AuthTokenResponse>> Handle(RefreshCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            logger.LogWarning("Token refresh rejected — refresh token is empty");
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        var hash = tokenHasher.Hash(request.RefreshToken);

        var stored = await refreshTokenRepository.GetByTokenHashAsync(hash, cancellationToken);
        if (stored is null)
        {
            logger.LogWarning("Token refresh rejected — token hash not found in store");
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        if (stored.IsRevoked)
        {
            logger.LogWarning(
                "SECURITY ALERT: revoked refresh token reused — UserId={UserId} — assuming session breach, revoking all sessions",
                stored.UserId);
            await refreshTokenRepository.RevokeAllForUserAsync(stored.UserId, DateTimeOffset.UtcNow, cancellationToken);
            await refreshTokenRepository.SaveChangesAsync(cancellationToken);
            await securityAlertDispatcher.NotifyAsync(stored.UserId, SecurityAlertType.SessionBreachDetected, cancellationToken);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        if (stored.IsExpired)
        {
            logger.LogWarning("Token refresh rejected — UserId={UserId} token is expired", stored.UserId);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        if (stored.User.IsDeleted || !stored.User.IsActive)
        {
            logger.LogWarning(
                "Token refresh rejected — UserId={UserId} is deleted or inactive; revoking all tokens",
                stored.UserId);
            await refreshTokenRepository.RevokeAllForUserAsync(stored.UserId, DateTimeOffset.UtcNow, cancellationToken);
            await refreshTokenRepository.SaveChangesAsync(cancellationToken);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.RefreshTokenUserInactive", "User is inactive or deleted."));
        }

        // Atomic claim: of two parallel refreshes with the same token only one UPDATE matches
        // the still-unrevoked row. The loser is reuse — same response as a replayed token.
        if (!await refreshTokenRepository.TryRevokeAsync(stored.Id, DateTimeOffset.UtcNow, cancellationToken))
        {
            logger.LogWarning("Token refresh rejected — UserId={UserId} token already rotated by a concurrent request", stored.UserId);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
        }

        // Carry the session's workspace forward like SessionId. When it's missing (nullable
        // ON DELETE SET NULL — the workspace was deleted) or no longer usable (membership
        // removed/deactivated, or the workspace was suspended), fall back with the login rule:
        // LastWorkspaceId, then the oldest active membership. A user with nowhere to land gets
        // a clean 401 — never a retry loop.
        var sessionMembership = await sessionWorkspaceResolver.ResolveAsync(
            stored.User, stored.CurrentWorkspaceId, cancellationToken);
        if (sessionMembership is null)
        {
            logger.LogWarning(
                "Token refresh rejected — UserId={UserId} has no usable workspace",
                stored.UserId);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized(
                "Auth.NoUsableWorkspace",
                "You are no longer a member of any workspace."));
        }

        var response = await tokenIssuanceService.IssueAsync(
            stored.User,
            sessionMembership.WorkspaceId,
            sessionId: stored.SessionId,
            ipAddress: currentUserService.IpAddress,
            userAgent: currentUserService.UserAgent,
            cancellationToken: cancellationToken);

        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Refresh token rotated — UserId={UserId}", stored.UserId);
        return Result<AuthTokenResponse>.Success(response);
    }
}
