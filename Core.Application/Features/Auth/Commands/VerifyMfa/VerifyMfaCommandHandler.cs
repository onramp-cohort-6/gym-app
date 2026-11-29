using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Auth.Queries.Login;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Commands.VerifyMfa;

public sealed class VerifyMfaCommandHandler(
    IMfaChallengeTokenService mfaChallengeTokenService,
    IUserRepository userRepository,
    ITotpSecretProtector totpSecretProtector,
    ITotpService totpService,
    ITokenHasher tokenHasher,
    IRecoveryCodeRepository recoveryCodeRepository,
    IMfaOneTimeCodeRepository mfaOneTimeCodeRepository,
    ITokenIssuanceService tokenIssuanceService,
    IRefreshTokenRepository refreshTokenRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    ISessionWorkspaceResolver sessionWorkspaceResolver,
    ICurrentUserService currentUserService,
    IActivityLogService activityLogService,
    ILogger<VerifyMfaCommandHandler> logger) : IRequestHandler<VerifyMfaCommand, Result<AuthTokenResponse>>
{
    public async Task<Result<AuthTokenResponse>> Handle(VerifyMfaCommand request, CancellationToken cancellationToken)
    {
        var userId = mfaChallengeTokenService.ValidateChallengeToken(request.ChallengeToken ?? string.Empty);
        if (userId is null)
        {
            logger.LogWarning("MFA verification rejected — invalid or expired challenge token");
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaChallenge", "Invalid or expired MFA challenge."));
        }

        var user = await userRepository.GetByIdWithRoleAsync(userId.Value, cancellationToken);
        if (user is null || user.IsDeleted || !user.IsActive || user.IsLockedOut)
        {
            logger.LogWarning("MFA verification rejected — UserId={UserId} not eligible", userId);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaChallenge", "Invalid or expired MFA challenge."));
        }

        var code = request.Code ?? string.Empty;
        bool verified;
        var verifiedVia = request.Channel.ToString();

        if (request.Channel == MfaChannel.Totp)
        {
            // Behavior here is unchanged from the original TOTP-only implementation.
            if (!user.Mfa.IsTotpMfaEnabled || user.Mfa.TotpSecretEncrypted is null)
            {
                logger.LogWarning("MFA verification rejected — UserId={UserId} TOTP not enabled", user.Id);
                return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaChallenge", "Invalid or expired MFA challenge."));
            }

            var secret = totpSecretProtector.Decrypt(user.Mfa.TotpSecretEncrypted);
            verified = totpService.ValidateCode(secret, code);

            if (!verified)
            {
                var recoveryCodeHash = tokenHasher.Hash(code);
                var recoveryCode = await recoveryCodeRepository.GetUnusedByHashAsync(user.Id, recoveryCodeHash, cancellationToken);
                if (recoveryCode is not null)
                {
                    recoveryCode.UsedAt = DateTimeOffset.UtcNow;
                    verified = true;
                    verifiedVia = "RecoveryCode";
                }
            }
        }
        else
        {
            if (!IsChannelEnabled(user, request.Channel))
            {
                logger.LogWarning("MFA verification rejected — UserId={UserId} Channel={Channel} not enabled", user.Id, request.Channel);
                return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaChallenge", "Invalid or expired MFA challenge."));
            }

            var codeHash = tokenHasher.Hash(code);
            var oneTimeCode = await mfaOneTimeCodeRepository.GetValidByHashAsync(user.Id, request.Channel, codeHash, cancellationToken);
            verified = oneTimeCode is not null;
            if (oneTimeCode is not null)
            {
                oneTimeCode.UsedAt = DateTimeOffset.UtcNow;
            }
        }

        if (!verified)
        {
            // Per-user cap on top of the per-IP limiter: a botnet cannot out-guess a 6-digit code.
            // Shares the password-login failure counter, so repeated bad codes lock the account too.
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= User.MaxFailedLogins)
            {
                user.LockedUntil = DateTimeOffset.UtcNow.Add(User.LockDuration);
                user.FailedLoginCount = 0;
                logger.LogWarning("Account locked after repeated failed MFA codes — UserId={UserId}", user.Id);
            }
            await userRepository.SaveChangesAsync(cancellationToken);
            logger.LogWarning("MFA verification failed — UserId={UserId} Channel={Channel} invalid code", user.Id, request.Channel);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaCode", "Invalid authentication code."));
        }

        if (user.FailedLoginCount != 0)
            user.FailedLoginCount = 0;

        // Same login rule as LoginQueryHandler: LastWorkspaceId when still usable, otherwise
        // the oldest active membership. Checked after the code verifies — a user who no longer
        // has a usable workspace gets the honest "nowhere to land" failure here.
        var sessionMembership = await sessionWorkspaceResolver.ResolveAsync(user, user.LastWorkspaceId, cancellationToken);
        if (sessionMembership is null)
        {
            var hasMemberships = await workspaceMembershipRepository.ExistsForUserAsync(user.Id, cancellationToken);
            logger.LogWarning(
                "MFA login blocked — UserId={UserId} has no usable workspace (HasMemberships={HasMemberships})",
                user.Id, hasMemberships);
            return Result<AuthTokenResponse>.Failure(hasMemberships
                ? Error.Forbidden("Auth.WorkspaceDeactivated", "Your workspace has been deactivated. Contact your administrator.")
                : Error.Forbidden("Auth.NoUsableWorkspace", "You are not a member of any workspace. Contact your administrator."));
        }

        var response = await tokenIssuanceService.IssueAsync(
            user,
            sessionMembership.WorkspaceId,
            ipAddress: currentUserService.IpAddress,
            userAgent: currentUserService.UserAgent,
            cancellationToken: cancellationToken);
        await refreshTokenRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "User logged in via MFA — UserId={UserId} Email={Email} Via={Via}",
            user.Id, user.Email, verifiedVia);

        await activityLogService.LogAsync(
            userId: user.Id,
            workspaceId: sessionMembership.WorkspaceId,
            entityType: "Auth",
            entityId: Guid.Empty,
            action: "LoggedIn",
            metadata: JsonSerializer.Serialize(new { via = verifiedVia }),
            cancellationToken: cancellationToken);

        return Result<AuthTokenResponse>.Success(response);
    }

    private static bool IsChannelEnabled(User user, MfaChannel channel) => channel switch
    {
        MfaChannel.Email => user.Mfa.IsEmailMfaEnabled,
        MfaChannel.Sms => user.Mfa.IsSmsMfaEnabled,
        MfaChannel.WhatsApp => user.Mfa.IsWhatsAppMfaEnabled,
        MfaChannel.PushNotification => user.Mfa.IsPushMfaEnabled,
        _ => false
    };
}
