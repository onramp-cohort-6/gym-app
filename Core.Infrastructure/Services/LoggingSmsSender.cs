using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Dev-mode stand-in for a real SMS provider (Twilio/etc). Logs the message instead of
/// sending it — swap the DI registration for a real ISmsSender when a provider is chosen.
/// </summary>
public sealed class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender
{
    public bool DeliversExternally => false;

    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

    public Task SendAsync(string toPhoneNumber, string message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "[DEV SMS] To={ToPhoneNumber} Message={Message}",
            toPhoneNumber, message);
        return Task.CompletedTask;
    }
}
