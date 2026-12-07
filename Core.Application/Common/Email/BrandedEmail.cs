using System.Net;
using System.Text;
using Core.Application.Common.Options;

namespace Core.Application.Common.Email;

/// <summary>A piece of text inside a paragraph; <see cref="Bold"/> renders it as emphasis.</summary>
public sealed record EmailRun(string Text, bool Bold = false);

/// <summary>
/// One paragraph made of runs. A plain string converts implicitly. Every run is HTML-encoded when rendered, and a
/// line break inside a run's text becomes a line break in the message.
/// </summary>
public sealed record EmailParagraph(IReadOnlyList<EmailRun> Runs)
{
    public static implicit operator EmailParagraph(string text) => new([new EmailRun(text)]);

    public static EmailParagraph Of(params EmailRun[] runs) => new(runs);
}

/// <summary>The single call-to-action button. The URL is also printed under the button as a plain link.</summary>
public sealed record EmailButton(string Label, string Url);

/// <summary>What a branded message says. Everything is plain text; the builder does all encoding and layout.</summary>
/// <param name="Subject">The email subject. Used as given, also as the document title.</param>
/// <param name="Heading">Optional large heading at the top of the card.</param>
/// <param name="Paragraphs">Body paragraphs, in order.</param>
/// <param name="Button">Optional single button with a plain-link fallback.</param>
/// <param name="Footnote">Optional small print under the card content (expiry notice, "ignore this email").</param>
/// <param name="Preheader">Optional preview text shown next to the subject in the inbox list.</param>
public sealed record BrandedEmailMessage(
    string Subject,
    string? Heading,
    IReadOnlyList<EmailParagraph> Paragraphs,
    EmailButton? Button = null,
    string? Footnote = null,
    string? Preheader = null);

/// <summary>The rendered message: HTML part and its plain-text twin. The subject is carried unchanged.</summary>
public sealed record BrandedEmailContent(string Subject, string Html, string Text);

/// <summary>
/// The one email layout of the application, built in code (it does not use one of the provider's limited template
/// slots). Deliberately restrained: brand name, one heading, a few paragraphs, at most one button with a plain-link
/// fallback, a short footer, a dark-mode style block and a plain-text twin. No images, no tracking pixels. That is
/// what transactional mail looks like, and it keeps messages out of the Promotions tab far better than a
/// banner-and-image layout. Every dynamic value is HTML-encoded, so user-controlled names and notification text are
/// safe to pass in. One-time-code emails keep using the provider template (<see cref="CodeEmail"/>).
/// </summary>
public static class BrandedEmail
{
    public static BrandedEmailContent Build(BrandedEmailMessage message, EmailOptions email)
    {
        var brand = string.IsNullOrWhiteSpace(email.BrandName) ? "App" : email.BrandName.Trim();
        var support = string.IsNullOrWhiteSpace(email.SupportEmail) ? null : email.SupportEmail.Trim();
        var url = message.Button is null ? null : message.Button.Url;

        return new BrandedEmailContent(message.Subject, RenderHtml(message, brand, support, url), RenderText(message, brand, support));
    }

    /// <summary>
    /// Turns free text (a notification body) into paragraphs: blank lines separate paragraphs, a single line break
    /// stays a line break inside its paragraph.
    /// </summary>
    public static IReadOnlyList<EmailParagraph> ParagraphsFromText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return [];

        var normalised = text.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        var paragraphs = new List<EmailParagraph>();
        foreach (var block in normalised.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = block.Trim('\n');
            if (trimmed.Length > 0)
                paragraphs.Add(trimmed);
        }

        return paragraphs;
    }

    private static string RenderText(BrandedEmailMessage message, string brand, string? support)
    {
        var text = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(message.Heading))
            text.Append(message.Heading).Append("\n\n");

        foreach (var paragraph in message.Paragraphs)
            text.Append(string.Concat(paragraph.Runs.Select(r => r.Text))).Append("\n\n");

        if (message.Button is not null)
            text.Append(message.Button.Label).Append(": ").Append(message.Button.Url).Append("\n\n");

        if (!string.IsNullOrWhiteSpace(message.Footnote))
            text.Append(message.Footnote).Append("\n\n");

        if (support is not null)
            text.Append("Questions? ").Append(support).Append('\n');

        text.Append(brand).Append('\n');
        return text.ToString();
    }

    private static string RenderHtml(BrandedEmailMessage message, string brand, string? support, string? url)
    {
        static string e(string value) => WebUtility.HtmlEncode(value);

        static string Run(EmailRun run)
        {
            var encoded = e(run.Text).Replace("\r\n", "\n").Replace("\n", "<br>");
            return run.Bold ? $"<strong>{encoded}</strong>" : encoded;
        }

        var preheader = message.Preheader ?? message.Heading ?? message.Subject;

        var body = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(message.Heading))
            body.Append($"            <h1 class=\"h\" style=\"margin:0 0 12px 0;font-size:22px;line-height:1.3;font-weight:700;color:#0f172a;\">{e(message.Heading)}</h1>\n");

        foreach (var paragraph in message.Paragraphs)
        {
            body.Append("            <p class=\"t\" style=\"margin:0 0 20px 0;font-size:15px;line-height:1.6;color:#334155;\">")
                .Append(string.Concat(paragraph.Runs.Select(Run)))
                .Append("</p>\n");
        }

        if (message.Button is not null && url is not null)
        {
            var href = e(url);
            body.Append($$"""
            <table role="presentation" cellspacing="0" cellpadding="0" border="0" class="btn" style="margin:0 0 24px 0;">
              <tr>
                <td align="center" bgcolor="#4f46e5" style="border-radius:8px;">
                  <a href="{{href}}" style="display:inline-block;padding:12px 24px;font-size:15px;font-weight:600;line-height:1.2;color:#ffffff;text-decoration:none;border-radius:8px;">{{e(message.Button.Label)}}</a>
                </td>
              </tr>
            </table>
            <p class="m" style="margin:0 0 6px 0;font-size:13px;line-height:1.5;color:#64748b;">Button not working? Copy this link into your browser:</p>
            <p class="m" style="margin:0 0 24px 0;font-size:13px;line-height:1.5;word-break:break-all;"><a href="{{href}}" style="color:#4f46e5;text-decoration:none;">{{href}}</a></p>

""");
        }

        var footerLines = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(message.Footnote))
            footerLines.Append(e(message.Footnote));
        if (support is not null)
        {
            if (footerLines.Length > 0)
                footerLines.Append(' ');
            footerLines.Append($"Questions? <a href=\"mailto:{e(support)}\" style=\"color:#4f46e5;text-decoration:none;\">{e(support)}</a>.");
        }

        if (footerLines.Length > 0)
        {
            body.Append("            <hr class=\"rule\" style=\"border:0;border-top:1px solid #e2e8f0;margin:0 0 16px 0;\">\n");
            body.Append("            <p class=\"m\" style=\"margin:0;font-size:12px;line-height:1.6;color:#64748b;\">").Append(footerLines).Append("</p>\n");
        }

        return $$"""
<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="light dark">
<meta name="supported-color-schemes" content="light dark">
<title>{{e(message.Subject)}}</title>
<style>
  @media (prefers-color-scheme: dark) {
    .bg { background-color:#0f172a !important; }
    .card { background-color:#111827 !important; border-color:#1f2937 !important; }
    .h { color:#f9fafb !important; }
    .t { color:#d1d5db !important; }
    .m { color:#9ca3af !important; }
    .rule { border-color:#1f2937 !important; }
  }
  @media only screen and (max-width:600px) {
    .card { padding:24px !important; }
    .btn a { display:block !important; }
  }
</style>
</head>
<body class="bg" style="margin:0;padding:0;background-color:#f1f5f9;">
<div style="display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;">{{e(preheader)}}</div>
<table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" class="bg" style="background-color:#f1f5f9;">
  <tr>
    <td align="center" style="padding:32px 16px;">
      <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:560px;">
        <tr>
          <td align="center" style="padding:0 0 16px 0;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:18px;font-weight:700;letter-spacing:0.2px;color:#0f172a;" class="h">{{e(brand)}}</td>
        </tr>
        <tr>
          <td class="card" style="background-color:#ffffff;border:1px solid #e2e8f0;border-radius:12px;padding:36px;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;">
{{body}}          </td>
        </tr>
        <tr>
          <td align="center" class="m" style="padding:16px 0 0 0;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:12px;color:#94a3b8;">&copy; {{DateTimeOffset.UtcNow.Year}} {{e(brand)}}</td>
        </tr>
      </table>
    </td>
  </tr>
</table>
</body>
</html>
""";
    }
}
