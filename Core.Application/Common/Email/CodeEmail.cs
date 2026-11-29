using Core.Application.Common.Options;

namespace Core.Application.Common.Email;

public enum CodeEmailKind
{
    VerifyEmail,
    ResetPassword,
    SignInCode,
}

/// <summary>A ready-to-send template email: the subject, the published template's alias and its variables.</summary>
public sealed record TemplateEmail(string Subject, string TemplateAlias, IReadOnlyDictionary<string, string> Variables);

/// <summary>
/// The ONE place that turns a one-time-code email into the variables the shared Resend "code"
/// template expects. The template itself holds only layout; every sentence comes from here, so
/// verify, reset and sign-in emails share one design.
/// <para>
/// Variable names are a contract with the Resend template: <c>TITLE</c>, <c>INTRO</c>, <c>CODE</c>,
/// <c>EXPIRES_MINUTES</c>, <c>IGNORE_NOTE</c>, <c>APP_URL</c>, <c>SUPPORT_EMAIL</c>, <c>YEAR</c> are always
/// sent (the template has no fallback for them); <c>FIRST_NAME</c> is sent only when known so the
/// template's own fallback ("there") applies.
/// </para>
/// </summary>
public static class CodeEmail
{
    public static Result<TemplateEmail> Build(
        CodeEmailKind kind,
        string code,
        int expiresMinutes,
        int year,
        EmailOptions email,
        AppUrlOptions app,
        string? firstName = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            return Result<TemplateEmail>.Failure(Error.Validation("Email.CodeRequired", "A code is required."));
        if (string.IsNullOrWhiteSpace(email.CodeTemplateAlias))
            return Result<TemplateEmail>.Failure(Error.Failure("Email.TemplateNotConfigured", "Email:CodeTemplateAlias is not set."));
        if (string.IsNullOrWhiteSpace(email.SupportEmail))
            return Result<TemplateEmail>.Failure(Error.Failure("Email.SupportEmailNotConfigured", "Email:SupportEmail is not set."));
        if (string.IsNullOrWhiteSpace(app.FrontendBaseUrl))
            return Result<TemplateEmail>.Failure(Error.Failure("Email.AppUrlNotConfigured", "App:FrontendBaseUrl is not set."));
        // A relative or scheme-less value (for example "pms.example.com") would produce a dead button link.
        if (!Uri.TryCreate(app.FrontendBaseUrl.Trim(), UriKind.Absolute, out var appUri)
            || (appUri.Scheme != Uri.UriSchemeHttp && appUri.Scheme != Uri.UriSchemeHttps))
            return Result<TemplateEmail>.Failure(Error.Failure("Email.AppUrlInvalid", "App:FrontendBaseUrl must be an absolute http(s) URL, for example https://app.example.com."));

        var (subject, title, intro, ignoreNote) = kind switch
        {
            CodeEmailKind.VerifyEmail => (
                "Your PMS verification code",
                "Verify your email",
                "Use the code below to confirm your email address and finish signing in to PMS.",
                "Didn't request this? You can safely ignore this email."),
            CodeEmailKind.ResetPassword => (
                "Your PMS password reset code",
                "Reset your password",
                "Use the code below to reset your password.",
                "Didn't request a reset? Your password is unchanged, so you can ignore this email."),
            CodeEmailKind.SignInCode => (
                "Your PMS sign-in code",
                "Your sign-in code",
                "Use the code below to finish signing in to PMS.",
                "Didn't try to sign in? Someone may know your password, so please change it."),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        var variables = new Dictionary<string, string>
        {
            ["TITLE"] = title,
            ["INTRO"] = intro,
            ["CODE"] = code,
            ["EXPIRES_MINUTES"] = expiresMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["IGNORE_NOTE"] = ignoreNote,
            ["APP_URL"] = app.FrontendBaseUrl,
            ["SUPPORT_EMAIL"] = email.SupportEmail,
            ["YEAR"] = year.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
        if (!string.IsNullOrWhiteSpace(firstName))
            variables["FIRST_NAME"] = firstName.Trim();

        return Result<TemplateEmail>.Success(new TemplateEmail(subject, email.CodeTemplateAlias, variables));
    }
}
