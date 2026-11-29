using Microsoft.Extensions.Options;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Infrastructure.Services;
using Xunit;

namespace Core.Test;

/// <summary>Pure unit tests for the shared code-built email layout and the notification email strategy built on it.</summary>
public sealed class BrandedEmailTests
{
    private static readonly EmailOptions TestEmail = new() { BrandName = "Acme", SupportEmail = "help@test.local" };

    [Fact]
    public void Encodes_every_dynamic_value_and_keeps_the_subject_untouched()
    {
        var message = new BrandedEmailMessage(
            Subject: "Hello <b>there</b> & friends",
            Heading: "<script>alert(1)</script>",
            Paragraphs: ["Line with <img src=x onerror=alert(1)> and \"quotes\""],
            Button: new EmailButton("Open <now>", "https://app.test/a?x=1&y=2"),
            Footnote: "Valid for <7> days");

        var content = BrandedEmail.Build(message, TestEmail);

        Assert.Equal("Hello <b>there</b> & friends", content.Subject);
        Assert.DoesNotContain("<script>", content.Html);
        Assert.DoesNotContain("<img", content.Html);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", content.Html);
        Assert.Contains("&quot;quotes&quot;", content.Html);
        Assert.Contains("Open &lt;now&gt;", content.Html);
        Assert.Contains("https://app.test/a?x=1&amp;y=2", content.Html);
        Assert.Contains("Valid for &lt;7&gt; days", content.Html);
    }

    [Fact]
    public void Renders_a_button_with_a_plain_link_fallback_only_when_a_button_is_given()
    {
        var withButton = BrandedEmail.Build(
            new BrandedEmailMessage("S", "H", ["P"], new EmailButton("Go", "https://app.test/go")), TestEmail);
        var withoutButton = BrandedEmail.Build(new BrandedEmailMessage("S", "H", ["P"]), TestEmail);

        Assert.Contains(">Go</a>", withButton.Html);
        Assert.Contains("Button not working?", withButton.Html);
        Assert.Contains("Go: https://app.test/go", withButton.Text);

        Assert.DoesNotContain("Button not working?", withoutButton.Html);
        Assert.DoesNotContain("bgcolor=\"#4f46e5\"", withoutButton.Html);
        Assert.DoesNotContain("https://", withoutButton.Text);
    }

    [Fact]
    public void Carries_a_plain_text_twin_with_brand_and_support_lines()
    {
        var content = BrandedEmail.Build(
            new BrandedEmailMessage("S", "Heading", ["First", "Second"], Footnote: "Small print"), TestEmail);

        Assert.Equal("Heading\n\nFirst\n\nSecond\n\nSmall print\n\nQuestions? help@test.local\nAcme\n", content.Text);
        Assert.Contains("mailto:help@test.local", content.Html);
        Assert.Contains("Acme", content.Html);
    }

    [Fact]
    public void Has_no_images_and_no_tracking_and_supports_dark_mode()
    {
        var content = BrandedEmail.Build(new BrandedEmailMessage("S", "H", ["P"]), TestEmail);

        Assert.DoesNotContain("<img", content.Html);
        Assert.Contains("prefers-color-scheme: dark", content.Html);
    }

    [Fact]
    public void Blank_brand_falls_back_to_the_default_and_no_support_line_is_printed()
    {
        var content = BrandedEmail.Build(new BrandedEmailMessage("S", null, ["P"]), new EmailOptions { BrandName = " " });

        Assert.Contains("PMS", content.Html);
        Assert.DoesNotContain("Questions?", content.Html);
        Assert.DoesNotContain("Questions?", content.Text);
        Assert.DoesNotContain("<h1", content.Html);
    }

    [Fact]
    public void Paragraphs_from_text_split_on_blank_lines_and_keep_single_line_breaks()
    {
        var paragraphs = BrandedEmail.ParagraphsFromText("Your code is: 123456\nIt expires soon.\r\n\r\nSecond paragraph");

        Assert.Equal(2, paragraphs.Count);
        Assert.Equal("Your code is: 123456\nIt expires soon.", paragraphs[0].Runs.Single().Text);

        var html = BrandedEmail.Build(new BrandedEmailMessage("S", null, paragraphs), TestEmail).Html;
        Assert.Contains("Your code is: 123456<br>It expires soon.", html);
    }

    [Fact]
    public void Invite_email_still_carries_names_in_bold_and_the_link_twice()
    {
        var content = InviteEmail.Build("Eve", "Acme Team", "User", "https://app.test/invite/abc", 7, TestEmail);

        Assert.Equal("Eve invited you to join Acme Team", content.Subject);
        Assert.Contains("<strong>Acme Team</strong>", content.Html);
        Assert.Contains("href=\"https://app.test/invite/abc\"", content.Html);
        Assert.Contains("Accept invitation: https://app.test/invite/abc", content.Text);
        Assert.Contains("7 days", content.Text);
    }

    [Fact]
    public async Task Notification_strategy_sends_one_multipart_message_with_an_encoded_body()
    {
        var sender = new RecordingSender();
        var strategy = new EmailNotificationStrategy(sender, Microsoft.Extensions.Options.Options.Create(TestEmail));

        var result = await strategy.SendAsync(
            "user@test.local", "Your verification code", "Your verification code is: 123456\nThis code expires in <5> minutes.", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("user@test.local", sender.To);
        Assert.Equal("Your verification code", sender.Subject);
        Assert.Contains("Your verification code is: 123456<br>", sender.Html);
        Assert.Contains("&lt;5&gt;", sender.Html);
        Assert.Contains("Your verification code is: 123456\nThis code expires in <5> minutes.", sender.PlainText);
        Assert.Equal(0, sender.PlainSendCount);
    }

    private sealed class RecordingSender : IEmailSender
    {
        public string? To { get; private set; }
        public string? Subject { get; private set; }
        public string? Html { get; private set; }
        public string? PlainText { get; private set; }
        public int PlainSendCount { get; private set; }

        public bool DeliversExternally => true;
        public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
        {
            PlainSendCount++;
            return Task.CompletedTask;
        }

        public Task SendAsync(string toEmail, string subject, string html, string? plainText, CancellationToken cancellationToken = default)
        {
            To = toEmail;
            Subject = subject;
            Html = html;
            PlainText = plainText;
            return Task.CompletedTask;
        }

        public Task SendTemplateAsync(string toEmail, TemplateEmail message, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
