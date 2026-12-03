using System.Security.Cryptography;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Notifications;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Phone;
using Core.Application.Common.Policy;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.EnableMfa;

/// <summary>
/// Per channel: Totp generates a secret pending confirmation (unchanged from the original
/// TOTP-only flow). Email flips on immediately — <see cref="IRequireVerifiedEmail"/> on the
/// command already proves ownership via Phase 8.7's email verification, no extra step needed.
/// Sms/WhatsApp send a code to the phone on file, pending confirmation. Push requires a
/// registered push device (<c>POST /account/push-devices</c>, or the older <see cref="MfaSettings.DevicePushToken"/>)
/// already on the account and flips on immediately.
/// </summary>
public sealed class EnableMfaCommandHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    ITotpService totpService,
    ITotpSecretProtector totpSecretProtector,
    ITokenHasher tokenHasher,
    IMfaOneTimeCodeRepository mfaOneTimeCodeRepository,
    IRecoveryCodeRepository recoveryCodeRepository,
    IRecoveryCodeIssuer recoveryCodeIssuer,
    IActivityLogService activityLogService,
    INotificationDispatcher notificationDispatcher,
    IPushDeviceRepository pushDeviceRepository,
    IOrganisationPolicy policy,
    ILogger<EnableMfaCommandHandler> logger) : IRequestHandler<EnableMfaCommand, Result<EnableMfaResponse>>
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);

    public async Task<Result<EnableMfaResponse>> Handle(EnableMfaCommand request, CancellationToken cancellationToken)
    {
        var snapshot = await policy.GetSnapshotAsync(cancellationToken);
        if (!snapshot.MfaFeatureEnabled)
        {
            logger.LogWarning("EnableMfa rejected — MFA is disabled app-wide");
            return Result<EnableMfaResponse>.Failure(Error.Forbidden(
                "Mfa.FeatureDisabled", "Two-factor authentication is currently disabled for this app."));
        }

        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<EnableMfaResponse>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(caller.UserId, cancellationToken);
        if (user is null)
            return Result<EnableMfaResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        return request.Channel switch
        {
            MfaChannel.Totp => await EnableTotpAsync(user, cancellationToken),
            MfaChannel.Email => await EnableEmailAsync(user, caller, cancellationToken),
            MfaChannel.Sms => await EnablePhoneChannelAsync(user, MfaChannel.Sms, cancellationToken),
            MfaChannel.WhatsApp => await EnablePhoneChannelAsync(user, MfaChannel.WhatsApp, cancellationToken),
            MfaChannel.PushNotification => await EnablePushAsync(user, caller, cancellationToken),
            _ => Result<EnableMfaResponse>.Failure(Error.Failure("Mfa.ChannelNotSupported", "Unsupported channel."))
        };
    }

    private async Task<Result<EnableMfaResponse>> EnableTotpAsync(User user, CancellationToken cancellationToken)
    {
        if (user.Mfa.IsTotpMfaEnabled)
            return Result<EnableMfaResponse>.Failure(Error.Conflict("Mfa.AlreadyEnabled", "TOTP is already enabled."));

        var secret = totpService.GenerateSecret();
        user.Mfa.TotpSecretEncrypted = totpSecretProtector.Encrypt(secret);
        await userRepository.SaveChangesAsync(cancellationToken);

        var provisioningUri = totpService.BuildProvisioningUri(secret, user.Email ?? user.Username ?? user.Id.ToString());
        return Result<EnableMfaResponse>.Success(new EnableMfaResponse(
            RequiresConfirmation: true, Secret: secret, ProvisioningUri: provisioningUri));
    }

    private async Task<Result<EnableMfaResponse>> EnableEmailAsync(User user, CallerContext caller, CancellationToken cancellationToken)
    {
        if (user.Mfa.IsEmailMfaEnabled)
            return Result<EnableMfaResponse>.Failure(Error.Conflict("Mfa.AlreadyEnabled", "Email MFA is already enabled."));

        // S4b: the verified-email gate stands down for username-only users, so this channel
        // must refuse them itself — there is no address to deliver a code to.
        if (string.IsNullOrWhiteSpace(user.Email))
            return Result<EnableMfaResponse>.Failure(Error.Conflict("Mfa.EmailRequired", "Email MFA needs an email address on the account."));

        user.Mfa.IsEmailMfaEnabled = true;
        var recoveryCodes = await IssueRecoveryCodesIfNoneAsync(user.Id, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);
        await LogEnabledAsync(caller, MfaChannel.Email, cancellationToken);

        logger.LogInformation("Email MFA enabled — UserId={UserId}", user.Id);
        return Result<EnableMfaResponse>.Success(new EnableMfaResponse(RequiresConfirmation: false, RecoveryCodes: recoveryCodes));
    }

    private async Task<Result<EnableMfaResponse>> EnablePhoneChannelAsync(User user, MfaChannel channel, CancellationToken cancellationToken)
    {
        var alreadyEnabled = channel == MfaChannel.Sms ? user.Mfa.IsSmsMfaEnabled : user.Mfa.IsWhatsAppMfaEnabled;
        if (alreadyEnabled)
            return Result<EnableMfaResponse>.Failure(Error.Conflict("Mfa.AlreadyEnabled", $"{channel} MFA is already enabled."));

        if (user.PhoneNumbers.Count == 0)
            return Result<EnableMfaResponse>.Failure(Error.Failure("Mfa.PhoneNumberRequired", "Add a phone number to your profile first."));

        // Phase 6: only a number confirmed by an SMS code may receive MFA codes (and is then locked, see PhoneNumberRules).
        var phoneNumber = PhoneNumberRules.GetMfaRecipient(user);
        if (phoneNumber is null)
            return Result<EnableMfaResponse>.Failure(Error.Conflict(
                "Mfa.PhoneNotConfirmed", "Confirm your phone number with the code we text you before using it for two-factor sign-in."));

        var rawCode = GenerateNumericCode();
        mfaOneTimeCodeRepository.Add(new MfaOneTimeCode
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Channel = channel,
            CodeHash = tokenHasher.Hash(rawCode),
            ExpiresAt = DateTimeOffset.UtcNow.Add(CodeLifetime)
        });
        await mfaOneTimeCodeRepository.SaveChangesAsync(cancellationToken);

        var dispatchResult = await notificationDispatcher.DispatchAsync(
            channel, phoneNumber, "Your verification code",
            $"Your verification code is: {rawCode}\nThis code expires in 5 minutes.",
            cancellationToken);

        if (!dispatchResult.IsSuccess)
            return Result<EnableMfaResponse>.Failure(dispatchResult.Error);

        return Result<EnableMfaResponse>.Success(new EnableMfaResponse(RequiresConfirmation: true));
    }

    private async Task<Result<EnableMfaResponse>> EnablePushAsync(User user, CallerContext caller, CancellationToken cancellationToken)
    {
        if (user.Mfa.IsPushMfaEnabled)
            return Result<EnableMfaResponse>.Failure(Error.Conflict("Mfa.AlreadyEnabled", "Push MFA is already enabled."));

        if (string.IsNullOrWhiteSpace(user.Mfa.DevicePushToken)
            && await pushDeviceRepository.CountByUserAsync(user.Id, cancellationToken) == 0)
            return Result<EnableMfaResponse>.Failure(Error.Failure("Mfa.DeviceTokenRequired", "Register a device push token first."));

        user.Mfa.IsPushMfaEnabled = true;
        var recoveryCodes = await IssueRecoveryCodesIfNoneAsync(user.Id, cancellationToken);
        await userRepository.SaveChangesAsync(cancellationToken);
        await LogEnabledAsync(caller, MfaChannel.PushNotification, cancellationToken);

        logger.LogInformation("Push MFA enabled — UserId={UserId}", user.Id);
        return Result<EnableMfaResponse>.Success(new EnableMfaResponse(RequiresConfirmation: false, RecoveryCodes: recoveryCodes));
    }

    /// <summary>
    /// Email and Push switch on without a confirm step, so this is the only moment a user whose
    /// first channel is one of them can be given recovery codes (same rule as ConfirmMfa: only
    /// when no unused set exists, so a second channel never silently invalidates the first set).
    /// </summary>
    private async Task<IReadOnlyList<string>?> IssueRecoveryCodesIfNoneAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await recoveryCodeRepository.HasAnyUnusedAsync(userId, cancellationToken))
            return null;
        return recoveryCodeIssuer.IssueNewSet(userId);
    }

    private Task LogEnabledAsync(CallerContext caller, MfaChannel channel, CancellationToken cancellationToken) =>
        activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "User",
            entityId: caller.UserId,
            action: "MfaChannelEnabled",
            metadata: JsonSerializer.Serialize(new { channel = channel.ToString() }),
            cancellationToken: cancellationToken);

    private static string GenerateNumericCode() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
}
