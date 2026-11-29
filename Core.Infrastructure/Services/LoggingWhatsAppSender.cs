using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Dev-mode stand-in for a real WhatsApp provider (Twilio/Meta WhatsApp API). Logs the message
/// instead of sending it — swap the DI registration for a real IWhatsAppSender when a provider is chosen.
/// </summary>
public sealed class LoggingWhatsAppSender(ILogger<LoggingWhatsAppSender> logger) : IWhatsAppSender
{
    public bool DeliversExternally => false;

    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

    public Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "[DEV WHATSAPP] To={ToPhoneNumber} Message={Message}",
            toPhoneNumber, message);
        return Task.CompletedTask;
    }
}
