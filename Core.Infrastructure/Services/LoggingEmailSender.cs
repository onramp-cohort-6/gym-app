using Microsoft.Extensions.Logging;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;

namespace Core.Infrastructure.Services;

/// <summary>
/// Dev-mode stand-in for a real email provider (SMTP/SendGrid/etc). Logs the message instead
/// of sending it — swap the DI registration for a real IEmailSender when a provider is chosen.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public bool DeliversExternally => false;

    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "[DEV EMAIL] To={ToEmail} Subject={Subject}\n{Body}",
            toEmail, subject, body);
        return Task.CompletedTask;
    }

    public Task SendTemplateAsync(string toEmail, TemplateEmail message, CancellationToken cancellationToken = default)
    {
        // The variables hold one-time codes, so log only their names, never their values.
        logger.LogInformation(
            "[DEV EMAIL] To={ToEmail} Subject={Subject} Template={Template} Variables={Variables}",
            toEmail, message.Subject, message.TemplateAlias, string.Join(",", message.Variables.Keys));
        return Task.CompletedTask;
    }
}
