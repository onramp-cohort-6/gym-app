using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Notifications;
using Core.Application.Common.Notifications;
using Core.Domain.Identity;

namespace Core.Infrastructure.Services;

/// <summary>
/// The "recipient" for push is not an email/phone: either <c>user:{id}</c> (every device that user registered,
/// see <see cref="PushRecipient"/>; tokens Firebase rejects are pruned) or one raw device token (the legacy
/// <c>MfaSettings.DevicePushToken</c>).
/// </summary>
public sealed class PushNotificationStrategy(
    IPushNotificationSender pushNotificationSender,
    IPushDeliveryService pushDeliveryService) : INotificationStrategy
{
    public MfaChannel Channel => MfaChannel.PushNotification;

    public async Task<Result> SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        if (!PushRecipient.TryGetUserId(recipient, out var userId))
        {
            await pushNotificationSender.SendAsync(recipient, subject, body, cancellationToken);
            return Result.Success();
        }

        var result = await pushDeliveryService.SendToUserAsync(userId, subject, body, null, cancellationToken);
        if (result.Attempted == 0)
            return Result.Failure(Error.Failure("Mfa.RecipientMissing", "No delivery address is configured for this channel."));
        if (result.Delivered == 0)
            return Result.Failure(Error.Failure("Push.DeliveryFailed", "The push notification could not be delivered to any of your devices."));
        return Result.Success();
    }
}
