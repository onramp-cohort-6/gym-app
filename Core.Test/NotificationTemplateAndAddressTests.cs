using Core.Application.Common.Notifications;
using Core.Domain.Notifications;
using Core.Infrastructure.Services;
using Xunit;

namespace Core.Test;

/// <summary>Phase 10 — pure rules: E.164 normalisation, per-type WhatsApp templates with placeholder substitution, and Twilio error classification.</summary>
public sealed class NotificationTemplateAndAddressTests
{
    // ── E.164 ─────────────────────────────────────────────────────────────────

    /// <summary>Typical user input shapes normalise to E.164.</summary>
    [Theory]
    [InlineData(null, "+15551234567", "+15551234567")]
    [InlineData(null, "+1 (555) 123-4567", "+15551234567")]
    [InlineData(null, "0015551234567", "+15551234567")]
    [InlineData("+961", "03 123 456", "+9613123456")]
    [InlineData("961", "3123456", "+9613123456")]
    [InlineData("+44", "07911 123456", "+447911123456")]
    [InlineData(null, "whatsapp:+15551234567", "+15551234567")]
    public void TryNormalize_accepts_common_shapes(string? dial, string number, string expected)
    {
        Assert.True(WhatsAppAddress.TryNormalize(dial, number, out var e164));
        Assert.Equal(expected, e164);
    }

    /// <summary>A number with no country information, letters, or an impossible length is refused instead of guessed.</summary>
    [Theory]
    [InlineData(null, "0551234567")]
    [InlineData(null, "+12")]
    [InlineData(null, "+1234567890123456")]
    [InlineData("+1", "abc")]
    [InlineData(null, "")]
    [InlineData(null, null)]
    [InlineData(null, "+0551234567")]
    public void TryNormalize_refuses_unusable_numbers(string? dial, string? number)
    {
        Assert.False(WhatsAppAddress.TryNormalize(dial, number, out _));
    }

    /// <summary>The Twilio form is the whatsapp: prefix plus E.164, and masking keeps only the last four digits.</summary>
    [Fact]
    public void Twilio_address_and_mask()
    {
        Assert.True(WhatsAppAddress.TryToTwilioAddress("+1 555 123 4567", out var address));
        Assert.Equal("whatsapp:+15551234567", address);
        Assert.Equal("+*******4567", WhatsAppAddress.Mask("+15551234567"));
        Assert.Equal("****", WhatsAppAddress.Mask("123"));
        Assert.Equal("(none)", WhatsAppAddress.Mask(null));
    }

    // ── templates ─────────────────────────────────────────────────────────────

    /// <summary>Every notification type has its own template, and the placeholders are substituted.</summary>
    [Theory]
    [InlineData(NotificationType.Info, "Maintenance\n\nTonight at 22:00\n\nhttps://x.test/m")]
    [InlineData(NotificationType.Success, "Success: Maintenance\n\nTonight at 22:00\n\nhttps://x.test/m")]
    [InlineData(NotificationType.Warning, "Warning: Maintenance\n\nTonight at 22:00\n\nhttps://x.test/m")]
    [InlineData(NotificationType.Error, "Error: Maintenance\n\nTonight at 22:00\n\nhttps://x.test/m")]
    [InlineData(NotificationType.Announcement, "Announcement: Maintenance\n\nTonight at 22:00\n\nhttps://x.test/m")]
    public void Each_type_has_a_template(NotificationType type, string expected)
    {
        Assert.Equal(expected, NotificationTemplates.RenderWhatsApp(type, "Maintenance", "Tonight at 22:00", "https://x.test/m"));
    }

    /// <summary>An absent link leaves no blank tail.</summary>
    [Fact]
    public void A_missing_link_leaves_no_trailing_blank_lines()
    {
        Assert.Equal("Warning: Hi\n\nBody", NotificationTemplates.RenderWhatsApp(NotificationType.Warning, "Hi", "Body", null));
    }

    /// <summary>Substitution is one pass: placeholder-looking text inside a title or body is data, never expanded.</summary>
    [Fact]
    public void Substitution_is_single_pass()
    {
        var text = NotificationTemplates.RenderWhatsApp(NotificationType.Info, "{body}", "{link} {type}", "https://x.test");
        Assert.Equal("{body}\n\n{link} {type}\n\nhttps://x.test", text);
    }

    /// <summary>A configured override replaces the built-in template for that type only; unknown placeholders stay as written.</summary>
    [Fact]
    public void Overrides_replace_a_single_type()
    {
        var overrides = new Dictionary<string, string> { ["warning"] = "[{type}] {title} - {body} {unknown}", ["Info"] = "   " };

        Assert.Equal("[Warning] A - B {unknown}", NotificationTemplates.RenderWhatsApp(NotificationType.Warning, "A", "B", null, overrides));
        Assert.Equal("A\n\nB", NotificationTemplates.RenderWhatsApp(NotificationType.Info, "A", "B", null, overrides));   // blank override ignored
    }

    /// <summary>A very long body is cut to stay under Twilio's WhatsApp limit.</summary>
    [Fact]
    public void Long_messages_are_truncated()
    {
        var text = NotificationTemplates.RenderWhatsApp(NotificationType.Info, "T", new string('x', 5000), null);
        Assert.Equal(NotificationTemplates.MaxMessageLength, text.Length);
        Assert.EndsWith("…", text);
    }

    // ── Twilio error classification ───────────────────────────────────────────

    /// <summary>Permanent and transient classification, including the HTTP fallback.</summary>
    [Theory]
    [InlineData(400, "21211", false)]
    [InlineData(400, "63016", false)]
    [InlineData(400, "63018", true)]
    [InlineData(429, null, true)]
    [InlineData(500, null, true)]
    [InlineData(401, null, true)]
    [InlineData(404, null, false)]
    [InlineData(400, null, false)]
    [InlineData(500, "21211", false)]   // a known permanent Twilio code wins over the HTTP status
    public void Classifier_decides_retryability(int http, string? code, bool transient)
    {
        Assert.Equal(transient, TwilioErrorClassifier.IsTransient(http, code));
    }
}
