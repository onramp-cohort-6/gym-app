using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Notifications;
using Core.Domain.Identity;

namespace Core.Infrastructure.Services;

public sealed class WhatsAppNotificationStrategy(IWhatsAppSender whatsAppSender) : INotificationStrategy
{
    public MfaChannel Channel => MfaChannel.WhatsApp;

    public async Task<Result> SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        await whatsAppSender.SendAsync(recipient, body, cancellationToken);
        return Result.Success();
    }
}
