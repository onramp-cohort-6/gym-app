using Core.Application.Common.Options;

namespace Core.Application.Common.Email;

/// <summary>The rendered invitation: subject, HTML part and plain-text part.</summary>
public sealed record InviteEmailContent(string Subject, string Html, string Text);

/// <summary>
/// The workspace invitation email, built in code on the shared <see cref="BrandedEmail"/> layout (not a Resend
/// template, so it does not use one of the account's limited template slots). One heading, one sentence, one button,
/// a plain link as fallback and a short footer, with a plain-text twin. Every dynamic value (workspace and inviter
/// names are user-controlled) is HTML-encoded by the layout.
/// </summary>
public static class InviteEmail
{
    public static InviteEmailContent Build(
        string inviterName,
        string workspaceName,
        string roleName,
        string inviteUrl,
        int expiresInDays,
        EmailOptions email)
    {
        var brand = string.IsNullOrWhiteSpace(email.BrandName) ? "App" : email.BrandName.Trim();
        var inviter = string.IsNullOrWhiteSpace(inviterName) ? "A teammate" : inviterName.Trim();

        var message = new BrandedEmailMessage(
            Subject: $"{inviter} invited you to join {workspaceName}",
            Heading: $"You're invited to {workspaceName}",
            Paragraphs:
            [
                EmailParagraph.Of(
                    new EmailRun(inviter, Bold: true),
                    new EmailRun(" invited you to join "),
                    new EmailRun(workspaceName, Bold: true),
                    new EmailRun($" on {brand} as "),
                    new EmailRun(roleName, Bold: true),
                    new EmailRun(".")),
            ],
            Button: new EmailButton("Accept invitation", inviteUrl),
            Footnote: $"This invitation works for {expiresInDays} days. If you were not expecting it, you can ignore this email.",
            Preheader: $"{inviter} invited you to join {workspaceName} on {brand}.");

        var content = BrandedEmail.Build(message, email);
        return new InviteEmailContent(content.Subject, content.Html, content.Text);
    }
}
