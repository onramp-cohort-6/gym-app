using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Notifications;
using Core.Application.Common.Options;
using Core.Domain.Identity;

namespace Core.Infrastructure.Services;

/// <summary>
/// Delivers a dispatched notification (an MFA code, a security notice) by email on the shared
/// <see cref="BrandedEmail"/> layout: the subject becomes the heading, the body becomes paragraphs (blank line =
/// new paragraph, single line break kept), and both an HTML part and a plain-text twin are sent in one message.
/// The body is plain text from the caller and is HTML-encoded by the layout.
/// </summary>
public sealed class EmailNotificationStrategy(IEmailSender emailSender, IOptions<EmailOptions> emailOptions) : INotificationStrategy
{
    public MfaChannel Channel => MfaChannel.Email;

    public async Task<Result> SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        var content = BrandedEmail.Build(
            new BrandedEmailMessage(
                Subject: subject,
                Heading: subject,
                Paragraphs: BrandedEmail.ParagraphsFromText(body),
                Preheader: FirstLine(body)),
            emailOptions.Value);

        await emailSender.SendAsync(recipient, subject, content.Html, content.Text, cancellationToken);
        return Result.Success();
    }

    private static string? FirstLine(string body) =>
        body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
}
