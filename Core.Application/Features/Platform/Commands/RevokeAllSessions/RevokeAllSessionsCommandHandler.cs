using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Policy;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;

namespace Core.Application.Features.Platform.Commands.RevokeAllSessions;

/// <summary>
/// Platform-admin emergency command: kills every session at once. Order matters —
/// the cutoff is persisted through <see cref="IAccessTokenCutoff"/> (feature code
/// never touches AppSettings directly) BEFORE the mass revocation and BEFORE the
/// caller's fresh pair is issued, so the new access token's iat can never predate
/// the cutoff (same-second rule: iat second &gt;= cutoff second always survives).
/// The caller's new refresh row is added only after the set-based UPDATE ran, so
/// it is never caught by it.
/// </summary>
public sealed class RevokeAllSessionsCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITotpService totpService,
    ITotpSecretProtector totpSecretProtector,
    ITokenHasher tokenHasher,
    IMfaOneTimeCodeRepository mfaOneTimeCodeRepository,
    IRecoveryCodeRepository recoveryCodeRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ITokenIssuanceService tokenIssuanceService,
    ICurrentUserService currentUserService,
    IAccessTokenCutoff accessTokenCutoff,
    IOrganisationPolicy policy,
    ISessionRevocationSignal sessionRevocationSignal,
    IActivityLogService activityLogService,
    ILogger<RevokeAllSessionsCommandHandler> logger) : IRequestHandler<RevokeAllSessionsCommand, Result<AuthTokenResponse>>
{
    public async Task<Result<AuthTokenResponse>> Handle(RevokeAllSessionsCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<AuthTokenResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        if (!caller.IsPlatformAdmin)
        {
            logger.LogWarning(
                "RevokeAllSessions rejected — UserId={UserId} is not a platform admin", caller.UserId);
            return Result<AuthTokenResponse>.Failure(Error.Forbidden(
                "Auth.Forbidden", "Only a platform admin can revoke all sessions."));
        }

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<AuthTokenResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            logger.LogWarning("RevokeAllSessions rejected — UserId={UserId} bad password", caller.UserId);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials", "Current password is required."));
        }

        // MFA stands down app-wide with the feature flag — same rule as login, read
        // through the policy port. When it is on and the caller has any channel
        // enabled, a valid code is required too.
        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        if (snapshot.MfaFeatureEnabled && HasAnyMfaChannelEnabled(user) &&
            !await VerifyMfaCodeAsync(user, request.Code, cancellationToken))
        {
            logger.LogWarning("RevokeAllSessions rejected — UserId={UserId} missing or invalid MFA code", caller.UserId);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials", "A valid MFA code is required."));
        }

        var cutoffUtc = DateTimeOffset.UtcNow;

        // 1) Persist the access-token cutoff first — everything issued before this
        //    instant's second is dead to JWT validation. The write commits through
        //    the cutoff abstraction and refreshes this process's cache on return.
        await accessTokenCutoff.SetValidAfterAsync(cutoffUtc, cancellationToken);

        // 2) Revoke every refresh token in one set-based UPDATE.
        var revokedCount = await refreshTokenRepository.RevokeAllActiveAsync(
            cutoffUtc, caller.Email, cancellationToken);

        // 3) Issue the caller's fresh pair — the new refresh row did not exist when the
        //    UPDATE ran, and its access token's iat is at-or-after the cutoff second.
        var response = await tokenIssuanceService.IssueAsync(
            user,
            caller.WorkspaceId,
            sessionId: caller.SessionId,
            ipAddress: currentUserService.IpAddress,
            userAgent: currentUserService.UserAgent,
            cancellationToken: cancellationToken);
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        // 4) Close realtime connections — the in-process cutoff cache was already
        //    refreshed atomically with the write in step 1.
        await sessionRevocationSignal.NotifyAllSessionsRevokedAsync(cutoffUtc, cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "Auth",
            entityId: caller.UserId,
            action: "AllSessionsRevoked",
            metadata: JsonSerializer.Serialize(new { revokedRefreshTokens = revokedCount }),
            cancellationToken: cancellationToken);

        logger.LogWarning(
            "All sessions revoked — UserId={UserId} RevokedRefreshTokens={RevokedCount} ValidAfter={ValidAfter}",
            caller.UserId, revokedCount, cutoffUtc);

        return Result<AuthTokenResponse>.Success(response);
    }

    private static bool HasAnyMfaChannelEnabled(User user) =>
        user.Mfa.IsTotpMfaEnabled || user.Mfa.IsEmailMfaEnabled || user.Mfa.IsSmsMfaEnabled ||
        user.Mfa.IsWhatsAppMfaEnabled || user.Mfa.IsPushMfaEnabled;

    /// <summary>
    /// Accepts any valid second factor the caller has: a TOTP code, a TOTP recovery
    /// code, or a live one-time code on any enabled dispatch channel. Codes that verify
    /// are consumed (UsedAt stamped) like every other MFA check in the codebase.
    /// </summary>
    private async Task<bool> VerifyMfaCodeAsync(User user, string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        if (user.Mfa.IsTotpMfaEnabled && user.Mfa.TotpSecretEncrypted is not null &&
            totpService.ValidateCode(totpSecretProtector.Decrypt(user.Mfa.TotpSecretEncrypted), code))
        {
            return true;
        }

        var codeHash = tokenHasher.Hash(code);

        var recoveryCode = await recoveryCodeRepository.GetUnusedByHashAsync(user.Id, codeHash, cancellationToken);
        if (recoveryCode is not null)
        {
            recoveryCode.UsedAt = DateTimeOffset.UtcNow;
            return true;
        }

        foreach (var channel in new[] { MfaChannel.Email, MfaChannel.Sms, MfaChannel.WhatsApp, MfaChannel.PushNotification })
        {
            if (!IsDispatchChannelEnabled(user, channel))
                continue;

            var oneTimeCode = await mfaOneTimeCodeRepository.GetValidByHashAsync(user.Id, channel, codeHash, cancellationToken);
            if (oneTimeCode is not null)
            {
                oneTimeCode.UsedAt = DateTimeOffset.UtcNow;
                return true;
            }
        }

        return false;
    }

    private static bool IsDispatchChannelEnabled(User user, MfaChannel channel) => channel switch
    {
        MfaChannel.Email => user.Mfa.IsEmailMfaEnabled,
        MfaChannel.Sms => user.Mfa.IsSmsMfaEnabled,
        MfaChannel.WhatsApp => user.Mfa.IsWhatsAppMfaEnabled,
        MfaChannel.PushNotification => user.Mfa.IsPushMfaEnabled,
        _ => false
    };
}
