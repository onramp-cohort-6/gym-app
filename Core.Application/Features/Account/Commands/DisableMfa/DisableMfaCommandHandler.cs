using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.DisableMfa;

/// <summary>
/// Turning off any MFA channel is a security downgrade, so it's gated behind re-authentication
/// (current password, or a valid code for the channel being disabled, or a valid TOTP code as a
/// fallback) — a hijacked access token alone can't silently disable it. Cascades to revoking
/// every refresh token, forcing re-login on all devices, regardless of which channel.
/// </summary>
public sealed class DisableMfaCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITotpService totpService,
    ITotpSecretProtector totpSecretProtector,
    ITokenHasher tokenHasher,
    IMfaOneTimeCodeRepository mfaOneTimeCodeRepository,
    IRecoveryCodeRepository recoveryCodeRepository,
    IRefreshTokenRepository refreshTokenRepository,
    ISecurityAlertDispatcher securityAlertDispatcher,
    IActivityLogService activityLogService,
    ILogger<DisableMfaCommandHandler> logger) : IRequestHandler<DisableMfaCommand, Result>
{
    public async Task<Result> Handle(DisableMfaCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));

        if (!IsChannelEnabled(user, request.Channel))
            return Result.Success();

        var reAuthenticated = await VerifyReAuthAsync(user, request, cancellationToken);
        if (!reAuthenticated)
        {
            logger.LogWarning(
                "DisableMfa rejected — UserId={UserId} Channel={Channel} failed re-authentication",
                caller.UserId, request.Channel);
            return Result.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials", "Current password or a valid authentication code is required."));
        }

        switch (request.Channel)
        {
            case MfaChannel.Totp:
                user.Mfa.IsTotpMfaEnabled = false;
                user.Mfa.TotpSecretEncrypted = null;
                user.Mfa.TotpEnabledAt = null;
                break;
            case MfaChannel.Email:
                user.Mfa.IsEmailMfaEnabled = false;
                break;
            case MfaChannel.Sms:
                user.Mfa.IsSmsMfaEnabled = false;
                break;
            case MfaChannel.WhatsApp:
                user.Mfa.IsWhatsAppMfaEnabled = false;
                break;
            case MfaChannel.PushNotification:
                user.Mfa.IsPushMfaEnabled = false;
                break;
        }

        // Recovery codes belong to the account's MFA as a whole (they are accepted on any channel),
        // so they go only when the last channel goes — turning off TOTP while Email stays on must
        // not strand the user without their fallback.
        var anyChannelLeft = user.Mfa.IsTotpMfaEnabled || user.Mfa.IsEmailMfaEnabled || user.Mfa.IsSmsMfaEnabled ||
                             user.Mfa.IsWhatsAppMfaEnabled || user.Mfa.IsPushMfaEnabled;
        if (!anyChannelLeft)
            await recoveryCodeRepository.RemoveAllForUserAsync(caller.UserId, cancellationToken);

        await refreshTokenRepository.RevokeAllForUserAsync(
            caller.UserId, DateTimeOffset.UtcNow, Core.Domain.Identity.RefreshTokenRevokedReason.UserRevoked, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "MfaChannelDisabled",
            metadata: JsonSerializer.Serialize(new { channel = request.Channel.ToString() }),
            cancellationToken: cancellationToken);

        await securityAlertDispatcher.NotifyAsync(caller.UserId, SecurityAlertType.MfaDisabled, cancellationToken);

        logger.LogInformation(
            "MFA channel disabled — UserId={UserId} Channel={Channel} — all sessions revoked",
            caller.UserId, request.Channel);
        return Result.Success();
    }

    private async Task<bool> VerifyReAuthAsync(User user, DisableMfaCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.Password) && passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
            return true;

        if (string.IsNullOrWhiteSpace(request.Code))
            return false;

        if (request.Channel == MfaChannel.Totp)
        {
            return user.Mfa.TotpSecretEncrypted is not null &&
                   totpService.ValidateCode(totpSecretProtector.Decrypt(user.Mfa.TotpSecretEncrypted), request.Code);
        }

        var codeHash = tokenHasher.Hash(request.Code);
        var oneTimeCode = await mfaOneTimeCodeRepository.GetValidByHashAsync(user.Id, request.Channel, codeHash, cancellationToken);
        if (oneTimeCode is not null)
        {
            oneTimeCode.UsedAt = DateTimeOffset.UtcNow;
            return true;
        }

        // Fall back to a still-valid TOTP code, if the user also has TOTP enabled.
        return user.Mfa.IsTotpMfaEnabled && user.Mfa.TotpSecretEncrypted is not null &&
               totpService.ValidateCode(totpSecretProtector.Decrypt(user.Mfa.TotpSecretEncrypted), request.Code);
    }

    private static bool IsChannelEnabled(User user, MfaChannel channel) => channel switch
    {
        MfaChannel.Totp => user.Mfa.IsTotpMfaEnabled,
        MfaChannel.Email => user.Mfa.IsEmailMfaEnabled,
        MfaChannel.Sms => user.Mfa.IsSmsMfaEnabled,
        MfaChannel.WhatsApp => user.Mfa.IsWhatsAppMfaEnabled,
        MfaChannel.PushNotification => user.Mfa.IsPushMfaEnabled,
        _ => false
    };
}
