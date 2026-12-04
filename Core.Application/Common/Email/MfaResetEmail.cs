using System.Globalization;
using Core.Application.Common.Options;

namespace Core.Application.Common.Email;

/// <summary>
/// The notice sent the moment a delayed MFA reset is requested: what was asked, when it takes effect and a button to cancel it
/// (Plan.md Phase 8). Built in code on the shared <see cref="BrandedEmail"/> layout, like the invitation, so it never needs a
/// provider template. The cancel link carries the one-time token; it is not a sign-in link and only cancels.
/// </summary>
public static class MfaResetEmail
{
    public static BrandedEmailContent Build(string cancelUrl, DateTimeOffset completesAt, EmailOptions email)
    {
        var brand = string.IsNullOrWhiteSpace(email.BrandName) ? "PMS" : email.BrandName.Trim();
        var when = completesAt.UtcDateTime.ToString("d MMM yyyy 'at' HH:mm", CultureInfo.InvariantCulture) + " UTC";

        var message = new BrandedEmailMessage(
            Subject: $"Your {brand} two-factor reset is scheduled",
            Heading: "A two-factor reset was requested",
            Paragraphs:
            [
                EmailParagraph.Of(
                    new EmailRun($"Someone asked to remove every two-factor method and recovery code from your {brand} account. It will take effect on "),
                    new EmailRun(when, Bold: true),
                    new EmailRun(", and every device will be signed out when it does.")),
                EmailParagraph.Of(
                    new EmailRun("If this was you, there is nothing to do. After that moment you can sign in with your password and set up two-factor authentication again.")),
                EmailParagraph.Of(
                    new EmailRun("If this was not you, cancel it now", Bold: true),
                    new EmailRun(" and change your password.")),
            ],
            Button: new EmailButton("Cancel the reset", cancelUrl),
            Footnote: "You can cancel at any time before the reset takes effect. The link only cancels the request; it does not sign anyone in.",
            Preheader: $"A two-factor reset on your {brand} account takes effect on {when} unless you cancel it.");

        return BrandedEmail.Build(message, email);
    }
}
