using Core.Application.Common.Email;

namespace Core.Application.Common.Interfaces;

public interface IEmailSender
{
    /// <summary>True only for a real provider that delivers outside the process; false for the Logging stand-ins.</summary>
    bool DeliversExternally { get; }

    /// <summary>Cheap check that the provider's required settings are present. Never calls the external provider.</summary>
    Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default);

    Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);

    /// <summary>
    /// HTML message with a plain-text alternative. A multipart message (both parts) looks like personal mail to
    /// spam and tab classifiers; senders that cannot send both fall back to the HTML part only.
    /// </summary>
    Task SendAsync(string toEmail, string subject, string html, string? plainText, CancellationToken cancellationToken = default) =>
        SendAsync(toEmail, subject, html, cancellationToken);

    /// <summary>
    /// Sends a message built from a published provider template (see <see cref="CodeEmail"/>).
    /// The subject given here overrides the template's default subject.
    /// </summary>
    Task SendTemplateAsync(string toEmail, TemplateEmail message, CancellationToken cancellationToken = default);
}
