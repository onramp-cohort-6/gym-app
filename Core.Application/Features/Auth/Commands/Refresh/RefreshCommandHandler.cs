using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.Refresh;

public sealed class RefreshCommandHandler(
    ITokenIssuanceService tokenIssuanceService,
    ITokenHasher tokenHasher,
    IRefreshTokenRepository refreshTokenRepository,
    ISessionWorkspaceResolver sessionWorkspaceResolver,
    ICurrentUserService currentUserService,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    ILogger<RefreshCommandHandler> logger) : IRequestHandler<RefreshCommand, Result<AuthTokenResponse>>
{
    /// <summary>
    /// How long after a rotation the previous token may be shown again without it counting as theft (decision #8).
    /// Long enough for a duplicate or retried refresh, short enough that a stolen token replayed later still trips
    /// the breach cascade.
    /// </summary>
    public static readonly TimeSpan RotationGraceWindow = TimeSpan.FromSeconds(10);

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
            // Plan.md decision #5: only a token that was ROTATED OUT is evidence of theft when it comes back.
            // A token someone ended on purpose (logout, "sign out that device", password reset, deactivation, the
            // cascade itself) is just a dead credential: a clean 401, no cascade, no alert, so a stale tab cannot
            // sign the user out everywhere. A row with no recorded reason predates the column and counts as
            // rotated out, which is what every revoked row used to mean.
            var reason = stored.RevokedReason ?? RefreshTokenRevokedReason.RotatedOut;
            if (reason != RefreshTokenRevokedReason.RotatedOut)
            {
                logger.LogInformation(
                    "Token refresh rejected — UserId={UserId} token was revoked on purpose (Reason={Reason})", stored.UserId, reason);
                return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
            }

            // Decision #8, backend half: a client that fires two refreshes a moment apart (a second tab, a retry
            // after a timeout) presents the token the first call just rotated out. Inside the grace window that is
            // a lost race, not a theft: refuse it plainly. The newer token is untouched, so the winning call's
            // session carries on. (The pair the first call issued cannot be re-served: only the hash is stored.)
            if (stored.RevokedAt is { } rotatedAt && DateTimeOffset.UtcNow - rotatedAt < RotationGraceWindow)
            {
                logger.LogInformation(
                    "Token refresh rejected — UserId={UserId} replayed a token rotated out {Seconds:F1}s ago (inside the grace window)",
                    stored.UserId, (DateTimeOffset.UtcNow - rotatedAt).TotalSeconds);
                return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidRefreshToken", "Invalid refresh token."));
            }

            logger.LogWarning(
                "SECURITY ALERT: rotated-out refresh token reused — UserId={UserId} — assuming session breach, revoking all sessions",
                stored.UserId);
            await refreshTokenRepository.RevokeAllForUserAsync(
                stored.UserId, DateTimeOffset.UtcNow, RefreshTokenRevokedReason.BreachCascade, cancellationToken);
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
            await refreshTokenRepository.RevokeAllForUserAsync(
                stored.UserId, DateTimeOffset.UtcNow, RefreshTokenRevokedReason.Deactivated, cancellationToken);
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

        // Session-rotation anomaly signal (Phase 18): read the session's recent chain BEFORE the
        // replacement row exists, so the rotation being made now is the only new observation.
        var now = DateTimeOffset.UtcNow;
        IReadOnlyList<string> newReasons = [];
        try
        {
            var chain = await refreshTokenRepository.GetRotationSamplesAsync(
                stored.UserId, [stored.SessionId], now - SessionAnomalyRule.Window, cancellationToken);
            newReasons = SessionAnomalyRule.NewReasons(
                chain,
                new SessionRotationSample(stored.SessionId, currentUserService.IpAddress, currentUserService.UserAgent, now),
                now);
        }
        catch (Exception ex)
        {
            // Detection must never break a legitimate refresh.
            logger.LogError(ex, "Session anomaly check failed — UserId={UserId}", stored.UserId);
        }

        var response = await tokenIssuanceService.IssueAsync(
            stored.User,
            sessionMembership.WorkspaceId,
            sessionId: stored.SessionId,
            ipAddress: currentUserService.IpAddress,
            userAgent: currentUserService.UserAgent,
            cancellationToken: cancellationToken);

        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        if (newReasons.Count > 0)
            await RaiseAnomalySignalAsync(stored.UserId, stored.SessionId, sessionMembership.WorkspaceId, newReasons, cancellationToken);

        logger.LogInformation("Refresh token rotated — UserId={UserId}", stored.UserId);
        return Result<AuthTokenResponse>.Success(response);
    }

    /// <summary>
    /// Detection only: logs the signal and alerts the user. Never throws and never refuses the
    /// refresh — a failure here must not sign a legitimate user out.
    /// </summary>
    private async Task RaiseAnomalySignalAsync(
        Guid userId, Guid sessionId, Guid workspaceId, IReadOnlyList<string> reasons, CancellationToken cancellationToken)
    {
        try
        {
            logger.LogWarning(
                "Session rotation anomaly — UserId={UserId} SessionId={SessionId} Reasons={Reasons}",
                userId, sessionId, string.Join(",", reasons));

            await activityLogService.LogAsync(
                userId: userId,
                workspaceId: workspaceId,
                entityType: "Session",
                entityId: sessionId,
                action: "SessionAnomalyDetected",
                metadata: JsonSerializer.Serialize(new { reasons }),
                cancellationToken: cancellationToken);

            await securityAlertDispatcher.NotifyAsync(userId, SecurityAlertType.SessionAnomalyDetected, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Session anomaly signal failed — UserId={UserId} SessionId={SessionId}", userId, sessionId);
        }
    }
}
