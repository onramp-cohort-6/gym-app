using Xunit;
using Core.Application.Common.Email;
using Core.Application.Common.Options;

namespace Core.Test;

public class CodeEmailTests
{
    private static readonly EmailOptions Email = new() { CodeTemplateAlias = "code-email", SupportEmail = "support@example.com" };
    private static readonly AppUrlOptions App = new() { FrontendBaseUrl = "https://app.example.com" };

    // The Resend template has no fallback for these: a missing one makes the API reject the send.
    private static readonly string[] AlwaysSent =
        ["TITLE", "INTRO", "CODE", "EXPIRES_MINUTES", "IGNORE_NOTE", "APP_URL", "SUPPORT_EMAIL", "YEAR"];

    [Theory]
    [InlineData(CodeEmailKind.VerifyEmail, "Your PMS verification code", "Verify your email")]
    [InlineData(CodeEmailKind.ResetPassword, "Your PMS password reset code", "Reset your password")]
    [InlineData(CodeEmailKind.SignInCode, "Your PMS sign-in code", "Your sign-in code")]
    public void Each_kind_has_its_own_subject_and_title_and_sends_every_required_variable(
        CodeEmailKind kind, string subject, string title)
    {
        var result = CodeEmail.Build(kind, "482913", 15, 2026, Email, App);

        Assert.True(result.IsSuccess);
        var message = result.Value!;
        Assert.Equal(subject, message.Subject);
        Assert.Equal("code-email", message.TemplateAlias);
        Assert.Equal(title, message.Variables["TITLE"]);
        foreach (var key in AlwaysSent)
            Assert.False(string.IsNullOrWhiteSpace(message.Variables[key]), key);
        Assert.Equal("482913", message.Variables["CODE"]);
        Assert.Equal("15", message.Variables["EXPIRES_MINUTES"]);
        Assert.Equal("2026", message.Variables["YEAR"]);
        Assert.Equal("https://app.example.com", message.Variables["APP_URL"]);
        Assert.Equal("support@example.com", message.Variables["SUPPORT_EMAIL"]);
    }

    [Fact]
    public void First_name_is_sent_only_when_known_so_the_template_fallback_applies()
    {
        var without = CodeEmail.Build(CodeEmailKind.VerifyEmail, "1", 5, 2026, Email, App).Value!;
        var blank = CodeEmail.Build(CodeEmailKind.VerifyEmail, "1", 5, 2026, Email, App, "   ").Value!;
        var with = CodeEmail.Build(CodeEmailKind.VerifyEmail, "1", 5, 2026, Email, App, "  Yasser ").Value!;

        Assert.False(without.Variables.ContainsKey("FIRST_NAME"));
        Assert.False(blank.Variables.ContainsKey("FIRST_NAME"));
        Assert.Equal("Yasser", with.Variables["FIRST_NAME"]);
    }

    [Fact]
    public void Reset_wording_is_not_the_verify_wording()
    {
        var verify = CodeEmail.Build(CodeEmailKind.VerifyEmail, "1", 5, 2026, Email, App).Value!;
        var reset = CodeEmail.Build(CodeEmailKind.ResetPassword, "1", 5, 2026, Email, App).Value!;

        Assert.NotEqual(verify.Variables["INTRO"], reset.Variables["INTRO"]);
        Assert.NotEqual(verify.Variables["IGNORE_NOTE"], reset.Variables["IGNORE_NOTE"]);
    }

    [Theory]
    [InlineData("", "support@example.com", "https://app.example.com", "Email.TemplateNotConfigured")]
    [InlineData("code-email", "", "https://app.example.com", "Email.SupportEmailNotConfigured")]
    [InlineData("code-email", "support@example.com", "", "Email.AppUrlNotConfigured")]
    public void Missing_configuration_is_a_failure_not_a_half_filled_email(
        string alias, string support, string appUrl, string expectedCode)
    {
        var result = CodeEmail.Build(
            CodeEmailKind.VerifyEmail, "482913", 15, 2026,
            new EmailOptions { CodeTemplateAlias = alias, SupportEmail = support },
            new AppUrlOptions { FrontendBaseUrl = appUrl });

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedCode, result.Error.Code);
    }

    [Fact]
    public void An_empty_code_is_refused()
    {
        var result = CodeEmail.Build(CodeEmailKind.VerifyEmail, " ", 15, 2026, Email, App);

        Assert.False(result.IsSuccess);
        Assert.Equal("Email.CodeRequired", result.Error.Code);
    }
}
