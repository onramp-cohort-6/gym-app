using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Notifications;
using Core.Domain.Identity;

namespace Core.Infrastructure.Services;

/// <summary>The "recipient" for push is the user's DevicePushToken, not an email/phone.</summary>
public sealed class PushNotificationStrategy(IPushNotificationSender pushNotificationSender) : INotificationStrategy
{
    public MfaChannel Channel => MfaChannel.PushNotification;

    public async Task<Result> SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        await pushNotificationSender.SendAsync(recipient, subject, body, cancellationToken);
        return Result.Success();
    }
}
