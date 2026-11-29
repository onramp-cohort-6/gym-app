using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Application.Features.Account.Commands.RegenerateRecoveryCodes;

/// <summary>
/// A POST, not a GET — generating (and thereby invalidating) recovery codes is a mutation; a
/// GET that regenerates state on every fetch would let anyone who merely views the page burn
/// the existing codes. Re-auth gated exactly like <see cref="DisableMfa.DisableMfaCommand"/>.
/// </summary>
public sealed class RegenerateRecoveryCodesCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITotpService totpService,
    ITotpSecretProtector totpSecretProtector,
    IRecoveryCodeRepository recoveryCodeRepository,
    IRecoveryCodeIssuer recoveryCodeIssuer,
    IActivityLogService activityLogService,
    ILogger<RegenerateRecoveryCodesCommandHandler> logger) : IRequestHandler<RegenerateRecoveryCodesCommand, Result<RegenerateRecoveryCodesResponse>>
{
    public async Task<Result<RegenerateRecoveryCodesResponse>> Handle(RegenerateRecoveryCodesCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<RegenerateRecoveryCodesResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<RegenerateRecoveryCodesResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var hasAnyChannelEnabled = user.Mfa.IsTotpMfaEnabled || user.Mfa.IsEmailMfaEnabled || user.Mfa.IsSmsMfaEnabled ||
                                    user.Mfa.IsWhatsAppMfaEnabled || user.Mfa.IsPushMfaEnabled;
        if (!hasAnyChannelEnabled)
            return Result<RegenerateRecoveryCodesResponse>.Failure(Error.Conflict("Mfa.NotEnabled", "Enable at least one MFA channel first."));

        var reAuthenticated =
            (!string.IsNullOrWhiteSpace(request.Password) && passwordHasher.VerifyPassword(request.Password, user.PasswordHash)) ||
            (!string.IsNullOrWhiteSpace(request.TotpCode) && user.Mfa.TotpSecretEncrypted is not null &&
             totpService.ValidateCode(totpSecretProtector.Decrypt(user.Mfa.TotpSecretEncrypted), request.TotpCode));

        if (!reAuthenticated)
        {
            logger.LogWarning("Recovery code regeneration rejected — UserId={UserId} failed re-authentication", caller.UserId);
            return Result<RegenerateRecoveryCodesResponse>.Failure(Error.Unauthorized(
                "Auth.InvalidCredentials", "Current password or a valid authentication code is required."));
        }

        await recoveryCodeRepository.RemoveAllForUserAsync(caller.UserId, cancellationToken);
        var recoveryCodes = recoveryCodeIssuer.IssueNewSet(caller.UserId);
        await recoveryCodeRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "RecoveryCodesRegenerated",
            metadata: null,
            cancellationToken: cancellationToken);

        logger.LogInformation("Recovery codes regenerated — UserId={UserId}", caller.UserId);
        return Result<RegenerateRecoveryCodesResponse>.Success(new RegenerateRecoveryCodesResponse(recoveryCodes));
    }
}
