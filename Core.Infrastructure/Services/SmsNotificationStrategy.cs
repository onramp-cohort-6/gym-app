using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Notifications;
using Core.Domain.Identity;

namespace Core.Infrastructure.Services;

public sealed class SmsNotificationStrategy(ISmsSender smsSender) : INotificationStrategy
{
    public MfaChannel Channel => MfaChannel.Sms;

    public async Task<Result> SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        await smsSender.SendAsync(recipient, body, cancellationToken);
        return Result.Success();
    }
}
