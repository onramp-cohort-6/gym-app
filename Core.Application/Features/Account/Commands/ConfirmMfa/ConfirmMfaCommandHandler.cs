using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.ConfirmMfa;

/// <summary>
/// Proves possession before a two-step channel (Totp/Sms/WhatsApp) actually flips on. Email
/// and Push never reach here — <see cref="EnableMfa.EnableMfaCommandHandler"/> activates them
/// immediately. Recovery codes are only (re)generated the first time any channel is confirmed —
/// confirming a second channel later must not silently invalidate an already-issued set.
/// </summary>
public sealed class ConfirmMfaCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    ITotpService totpService,
    ITotpSecretProtector totpSecretProtector,
    ITokenHasher tokenHasher,
    IMfaOneTimeCodeRepository mfaOneTimeCodeRepository,
    IRecoveryCodeRepository recoveryCodeRepository,
    IRecoveryCodeIssuer recoveryCodeIssuer,
    IActivityLogService activityLogService,
    ILogger<ConfirmMfaCommandHandler> logger) : IRequestHandler<ConfirmMfaCommand, Result<ConfirmMfaResponse>>
{
    public async Task<Result<ConfirmMfaResponse>> Handle(ConfirmMfaCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ConfirmMfaResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<ConfirmMfaResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        bool verified;

        switch (request.Channel)
        {
            case MfaChannel.Totp:
            {
                if (user.Mfa.IsTotpMfaEnabled)
                    return Result<ConfirmMfaResponse>.Failure(Error.Conflict("Mfa.AlreadyEnabled", "TOTP is already enabled."));
                if (user.Mfa.TotpSecretEncrypted is null)
                    return Result<ConfirmMfaResponse>.Failure(Error.Conflict("Mfa.SetupNotStarted", "Call enable before confirm."));

                var secret = totpSecretProtector.Decrypt(user.Mfa.TotpSecretEncrypted);
                verified = totpService.ValidateCode(secret, request.Code ?? string.Empty);
                if (verified)
                {
                    user.Mfa.IsTotpMfaEnabled = true;
                    user.Mfa.TotpEnabledAt = DateTimeOffset.UtcNow;
                }
                break;
            }

            case MfaChannel.Sms:
            case MfaChannel.WhatsApp:
            {
                var alreadyEnabled = request.Channel == MfaChannel.Sms ? user.Mfa.IsSmsMfaEnabled : user.Mfa.IsWhatsAppMfaEnabled;
                if (alreadyEnabled)
                    return Result<ConfirmMfaResponse>.Failure(Error.Conflict("Mfa.AlreadyEnabled", $"{request.Channel} MFA is already enabled."));

                var codeHash = tokenHasher.Hash(request.Code ?? string.Empty);
                var oneTimeCode = await mfaOneTimeCodeRepository.GetValidByHashAsync(user.Id, request.Channel, codeHash, cancellationToken);
                verified = oneTimeCode is not null;
                if (verified)
                {
                    oneTimeCode!.UsedAt = DateTimeOffset.UtcNow;
                    if (request.Channel == MfaChannel.Sms)
                        user.Mfa.IsSmsMfaEnabled = true;
                    else
                        user.Mfa.IsWhatsAppMfaEnabled = true;
                }
                break;
            }

            default:
                return Result<ConfirmMfaResponse>.Failure(Error.Failure(
                    "Mfa.ChannelDoesNotRequireConfirmation", "This channel does not require confirmation."));
        }

        if (!verified)
        {
            logger.LogWarning("MFA confirmation failed — UserId={UserId} Channel={Channel} invalid code", user.Id, request.Channel);
            return Result<ConfirmMfaResponse>.Failure(Error.Unauthorized("Mfa.InvalidCode", "Invalid authentication code."));
        }

        var hasExistingCodes = await recoveryCodeRepository.HasAnyUnusedAsync(user.Id, cancellationToken);
        var recoveryCodes = hasExistingCodes
            ? (IReadOnlyList<string>)Array.Empty<string>()
            : recoveryCodeIssuer.IssueNewSet(user.Id);

        await userRepository.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "MfaChannelEnabled",
            metadata: JsonSerializer.Serialize(new { channel = request.Channel.ToString() }),
            cancellationToken: cancellationToken);

        logger.LogInformation("MFA channel confirmed — UserId={UserId} Channel={Channel}", user.Id, request.Channel);
        return Result<ConfirmMfaResponse>.Success(new ConfirmMfaResponse(recoveryCodes));
    }
}
