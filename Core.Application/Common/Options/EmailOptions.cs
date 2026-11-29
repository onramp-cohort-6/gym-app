namespace Core.Application.Common.Options;

/// <summary>
/// <c>Provider</c> is a two-way switch: <c>"Logging"</c> (dev default — logs instead of sending,
/// see <c>LoggingEmailSender</c>) or <c>"Resend"</c> (production). Resend's own credential
/// (API key, default from-address) lives in the <c>resend-email</c> <c>AppIntegration</c> row, not
/// here — same split as <see cref="FileStorageOptions"/>.
/// <para>
/// <c>CodeTemplateAlias</c> is the alias of the published Resend template used for one-time-code
/// emails (verify email, reset password, sign-in code); <c>SupportEmail</c> is the contact shown
/// in its footer. Neither is a secret, so both live here and not in the integration row.
/// </para>
/// </summary>
public sealed class EmailOptions
{
    public string Provider { get; init; } = "Logging";

    public string CodeTemplateAlias { get; init; } = "code-email";

    public string SupportEmail { get; init; } = string.Empty;

    /// <summary>Product name shown in the invitation email header, subject and footer (not a secret).</summary>
    public string BrandName { get; init; } = "PMS";
}
