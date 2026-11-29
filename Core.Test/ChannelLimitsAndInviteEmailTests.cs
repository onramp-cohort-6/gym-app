using Core.Application.Common.Email;
using Core.Application.Common.Limits;
using Core.Application.Common.Options;
using Xunit;

namespace Core.Test;

/// <summary>Pure unit tests for the configurable channel limits parser and the code-built invitation email.</summary>
public sealed class ChannelLimitsAndInviteEmailTests
{
    [Fact]
    public void Email_limits_fall_back_to_defaults_when_nothing_is_set()
    {
        var limits = ChannelLimitsParser.ParseEmail(null);

        Assert.Equal(TimeSpan.FromMinutes(5), limits.InviteCooldown);
        Assert.Equal(TimeSpan.FromMinutes(1), limits.PasswordResetCooldown);
        Assert.Equal(TimeSpan.FromSeconds(60), limits.VerificationCooldown);
        Assert.Equal(5, limits.MaxCodesPerHour);
    }

    [Fact]
    public void Email_limits_read_configured_values()
    {
        var limits = ChannelLimitsParser.ParseEmail(
            """{"inviteCooldownMinutes":"10","passwordResetCooldownMinutes":"2","verificationCooldownSeconds":"30","maxCodesPerHour":"8"}""");

        Assert.Equal(TimeSpan.FromMinutes(10), limits.InviteCooldown);
        Assert.Equal(TimeSpan.FromMinutes(2), limits.PasswordResetCooldown);
        Assert.Equal(TimeSpan.FromSeconds(30), limits.VerificationCooldown);
        Assert.Equal(8, limits.MaxCodesPerHour);
    }

    [Fact]
    public void Email_limits_ignore_out_of_range_and_non_numeric_values()
    {
        var limits = ChannelLimitsParser.ParseEmail(
            """{"inviteCooldownMinutes":"-3","maxCodesPerHour":"0","verificationCooldownSeconds":"abc"}""");

        var d = EmailLimits.Defaults;
        Assert.Equal(d.InviteCooldown, limits.InviteCooldown);
        Assert.Equal(d.MaxCodesPerHour, limits.MaxCodesPerHour);
        Assert.Equal(d.VerificationCooldown, limits.VerificationCooldown);
    }

    [Fact]
    public void Email_limits_survive_malformed_json()
    {
        var limits = ChannelLimitsParser.ParseEmail("{not json");

        Assert.Equal(EmailLimits.Defaults.InviteCooldown, limits.InviteCooldown);
    }

    [Fact]
    public void Messaging_limits_read_twilio_and_push_settings()
    {
        var twilio = ChannelLimitsParser.ParseTwilio(
            """{"smsCooldownSeconds":"15","whatsappCooldownSeconds":"20","maxMessagesPerHour":"40"}""");

        Assert.Equal(TimeSpan.FromSeconds(15), twilio.SmsCooldown);
        Assert.Equal(TimeSpan.FromSeconds(20), twilio.WhatsAppCooldown);
        Assert.Equal(40, twilio.MaxMessagesPerHour);
        Assert.Equal(TimeSpan.FromSeconds(7), ChannelLimitsParser.ParsePushCooldown("""{"pushCooldownSeconds":"7"}"""));
    }

    [Fact]
    public void Invite_email_encodes_user_controlled_values_and_carries_a_plain_text_twin()
    {
        var content = InviteEmail.Build(
            inviterName: "Eve <script>alert(1)</script>",
            workspaceName: "Acme \"Corp\" & Sons",
            roleName: "User",
            inviteUrl: "https://app.test/invite/abc%2Fdef",
            expiresInDays: 7,
            email: new EmailOptions { BrandName = "PMS", SupportEmail = "help@test.local" });

        Assert.DoesNotContain("<script>", content.Html);
        Assert.Contains("&lt;script&gt;", content.Html);
        Assert.Contains("Acme &quot;Corp&quot; &amp; Sons", content.Html);
        Assert.Contains("https://app.test/invite/abc%2Fdef", content.Html);

        Assert.Contains("https://app.test/invite/abc%2Fdef", content.Text);
        Assert.Contains("7 days", content.Text);
        Assert.Contains("help@test.local", content.Text);
        Assert.StartsWith("Eve", content.Subject);
    }

    [Fact]
    public void Invite_email_uses_safe_fallbacks_for_blank_inviter_and_brand()
    {
        var content = InviteEmail.Build("  ", "Team", "User", "https://app.test/invite/x", 3, new EmailOptions { BrandName = " " });

        Assert.StartsWith("A teammate invited you", content.Subject);
        Assert.Contains("on PMS", content.Text);
    }
}
