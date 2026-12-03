using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Queries.GetMyMfaStatus;

public sealed class GetMyMfaStatusQueryHandler(
    ICallerContextService callerContextService,
    IUserRepository userRepository,
    IRecoveryCodeRepository recoveryCodeRepository,
    IPushDeviceRepository pushDeviceRepository) : IRequestHandler<GetMyMfaStatusQuery, Result<MfaStatusResponse>>
{
    public async Task<Result<MfaStatusResponse>> Handle(GetMyMfaStatusQuery request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<MfaStatusResponse>.Failure(callerResult.Error);

        var user = await userRepository.GetByIdWithRoleAndProfileCollectionsAsync(callerResult.Value!.UserId, cancellationToken);
        if (user is null)
            return Result<MfaStatusResponse>.Failure(Error.NotFound("User.NotFound", "User not found."));

        var enabled = new List<MfaChannel>();
        if (user.Mfa.IsTotpMfaEnabled) enabled.Add(MfaChannel.Totp);
        if (user.Mfa.IsEmailMfaEnabled) enabled.Add(MfaChannel.Email);
        if (user.Mfa.IsSmsMfaEnabled) enabled.Add(MfaChannel.Sms);
        if (user.Mfa.IsWhatsAppMfaEnabled) enabled.Add(MfaChannel.WhatsApp);
        if (user.Mfa.IsPushMfaEnabled) enabled.Add(MfaChannel.PushNotification);

        var remaining = await recoveryCodeRepository.CountUnusedAsync(user.Id, cancellationToken);

        return Result<MfaStatusResponse>.Success(new MfaStatusResponse(
            EnabledChannels: enabled,
            PreferredChannel: user.Mfa.PreferredMfaChannel,
            RecoveryCodesRemaining: remaining,
            HasPhoneNumber: user.PhoneNumbers.Any(p => !string.IsNullOrWhiteSpace(p.Number)),
            HasDevicePushToken: !string.IsNullOrWhiteSpace(user.Mfa.DevicePushToken)
                || await pushDeviceRepository.CountByUserAsync(user.Id, cancellationToken) > 0,
            HasEmail: !string.IsNullOrWhiteSpace(user.Email),
            HasConfirmedPhoneNumber: user.GetMfaPhoneNumber() is not null));
    }
}
