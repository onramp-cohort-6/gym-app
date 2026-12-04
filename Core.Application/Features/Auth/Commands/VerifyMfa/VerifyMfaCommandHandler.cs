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
    IConsumedMfaChallengeRepository consumedChallenges,
    IMfaOneTimeCodeRepository mfaOneTimeCodeRepository,
    ITokenIssuanceService tokenIssuanceService,
    IRefreshTokenRepository refreshTokenRepository,
    IWorkspaceMembershipRepository workspaceMembershipRepository,
    ISessionWorkspaceResolver sessionWorkspaceResolver,
    ICurrentUserService currentUserService,
    INewDeviceLoginAlerter newDeviceLoginAlerter,
    IActivityLogService activityLogService,
    ILogger<VerifyMfaCommandHandler> logger) : IRequestHandler<VerifyMfaCommand, Result<AuthTokenResponse>>
{
    public async Task<Result<AuthTokenResponse>> Handle(VerifyMfaCommand request, CancellationToken cancellationToken)
    {
        var challenge = mfaChallengeTokenService.ValidateChallenge(request.ChallengeToken ?? string.Empty);
        var userId = challenge?.UserId;
        if (challenge is null || userId is null)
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
            // The Totp channel doubles as the "authenticator app or recovery code" entry: a recovery
            // code needs no delivery service, so it is accepted here even when TOTP itself is not
            // enabled (a user whose only channel is Email/SMS/Push) and the channel is unreachable.
            var totpEnabled = user.Mfa.IsTotpMfaEnabled && user.Mfa.TotpSecretEncrypted is not null;
            if (!totpEnabled && !HasAnyChannelEnabled(user))
            {
                logger.LogWarning("MFA verification rejected — UserId={UserId} TOTP not enabled", user.Id);
                return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaChallenge", "Invalid or expired MFA challenge."));
            }

            verified = totpEnabled && totpService.ValidateCode(totpSecretProtector.Decrypt(user.Mfa.TotpSecretEncrypted!), code);

            if (!verified && await TryConsumeRecoveryCodeAsync(user, code, cancellationToken))
            {
                verified = true;
                verifiedVia = "RecoveryCode";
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
            // Spend the code atomically: two parallel submissions of the same code cannot both pass.
            verified = oneTimeCode is not null && await mfaOneTimeCodeRepository.TryConsumeAsync(oneTimeCode.Id, cancellationToken);
            if (!verified && await TryConsumeRecoveryCodeAsync(user, code, cancellationToken))
            {
                verified = true;
                verifiedVia = "RecoveryCode";
            }
        }

        if (!verified)
        {
            // Per-user cap on top of the per-IP limiter: a botnet cannot out-guess a 6-digit code.
            // Shares the password-login failure counter, so repeated bad codes lock the account too.
            // Atomic counter (one UPDATE per guess), so a burst of parallel wrong codes is counted in full.
            if (await userRepository.RegisterFailedLoginAsync(user.Id, cancellationToken))
                logger.LogWarning("Account locked after repeated failed MFA codes — UserId={UserId}", user.Id);
            logger.LogWarning("MFA verification failed — UserId={UserId} Channel={Channel} invalid code", user.Id, request.Channel);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaCode", "Invalid authentication code."));
        }

        // The challenge becomes a session once: a replay (or a parallel twin) of this same token is refused here,
        // after the code was spent but before anything is issued.
        if (!await consumedChallenges.TryConsumeAsync(challenge.TokenId, challenge.ExpiresAt, cancellationToken))
        {
            logger.LogWarning("MFA verification rejected — challenge token already used, UserId={UserId}", user.Id);
            return Result<AuthTokenResponse>.Failure(Error.Unauthorized("Auth.InvalidMfaChallenge", "Invalid or expired MFA challenge."));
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

        // Decision #7: alert (never refuse) when this client family is new to the account; before the new row exists.
        await newDeviceLoginAlerter.CheckAsync(
            user.Id, sessionMembership.WorkspaceId, currentUserService.UserAgent, cancellationToken);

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

    private async Task<bool> TryConsumeRecoveryCodeAsync(User user, string code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var recoveryCode = await recoveryCodeRepository.GetUnusedByHashAsync(user.Id, tokenHasher.Hash(code.Trim()), cancellationToken);
        if (recoveryCode is null)
            return false;

        // Atomic: one recovery code signs in once, even when submitted twice in parallel.
        return await recoveryCodeRepository.TryConsumeAsync(recoveryCode.Id, cancellationToken);
    }

    private static bool HasAnyChannelEnabled(User user) =>
        user.Mfa.IsTotpMfaEnabled || user.Mfa.IsEmailMfaEnabled || user.Mfa.IsSmsMfaEnabled ||
        user.Mfa.IsWhatsAppMfaEnabled || user.Mfa.IsPushMfaEnabled;

    private static bool IsChannelEnabled(User user, MfaChannel channel) => channel switch
    {
        MfaChannel.Email => user.Mfa.IsEmailMfaEnabled,
        MfaChannel.Sms => user.Mfa.IsSmsMfaEnabled,
        MfaChannel.WhatsApp => user.Mfa.IsWhatsAppMfaEnabled,
        MfaChannel.PushNotification => user.Mfa.IsPushMfaEnabled,
        _ => false
    };
}
