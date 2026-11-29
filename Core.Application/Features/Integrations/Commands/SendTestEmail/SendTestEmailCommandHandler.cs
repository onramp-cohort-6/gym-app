using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common;
using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;

namespace Core.Application.Features.Integrations.Commands.SendTestEmail;

public sealed class SendTestEmailCommandHandler(
    ICallerContextService callerContextService,
    IAppIntegrationRepository appIntegrationRepository,
    IEmailSender emailSender,
    IOptions<EmailOptions> emailOptions,
    IOptions<AppUrlOptions> appUrlOptions,
    ILogger<SendTestEmailCommandHandler> logger,
    IEmailServiceHealth? emailHealth = null) : IRequestHandler<SendTestEmailCommand, Result<SendTestEmailResponse>>
{
    private const string SampleCode = "123456";
    private const int SampleExpiresMinutes = 15;

    public async Task<Result<SendTestEmailResponse>> Handle(SendTestEmailCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SendTestEmailResponse>.Failure(callerResult.Error);

        if (!callerResult.Value!.IsPlatformAdmin)
        {
            logger.LogWarning("SendTestEmail denied for UserId={UserId} — caller is not SuperAdmin", callerResult.Value.UserId);
            return Result<SendTestEmailResponse>.Failure(
                Error.Forbidden("Auth.Forbidden", "Only SuperAdmin can send test emails."));
        }

        var integration = await appIntegrationRepository.GetByIdAsync(request.IntegrationId, cancellationToken);
        if (integration is null)
            return Result<SendTestEmailResponse>.Failure(
                Error.NotFound("AppIntegration.NotFound", "Integration not found."));

        if (integration.Code != "resend-email")
            return Result<SendTestEmailResponse>.Failure(
                Error.Validation("AppIntegration.NotEmailProvider", "This integration doesn't support test emails."));

        TemplateEmail? template = null;
        if (request.UseCodeTemplate)
        {
            var built = CodeEmail.Build(
                CodeEmailKind.VerifyEmail, SampleCode, SampleExpiresMinutes,
                DateTimeOffset.UtcNow.Year, emailOptions.Value, appUrlOptions.Value);
            if (!built.IsSuccess)
                return Result<SendTestEmailResponse>.Failure(built.Error);
            template = built.Value;
        }
        else if (!string.IsNullOrWhiteSpace(request.TemplateAlias))
        {
            // Any published template of the account: the alias picks it, the subject (when given) overrides
            // the template's own default, the variables fill its placeholders.
            var alias = request.TemplateAlias.Trim();
            template = new TemplateEmail(
                string.IsNullOrWhiteSpace(request.Subject) ? alias : request.Subject.Trim(),
                alias,
                request.Variables ?? new Dictionary<string, string>());
        }

        try
        {
            if (template is null)
                await emailSender.SendAsync(request.To, request.Subject!, request.Body!, cancellationToken);
            else
                await emailSender.SendTemplateAsync(request.To, template, cancellationToken);

            emailHealth?.RecordSuccess();   // a good real send also lifts an automatic gate suspension (S9)
            logger.LogInformation("Test email sent — To={To} Template={Template} by UserId={UserId}",
                request.To, template?.TemplateAlias, callerResult.Value.UserId);
            return Result<SendTestEmailResponse>.Success(new SendTestEmailResponse(true, null));
        }
        catch (Exception ex)
        {
            emailHealth?.RecordFailure();
            logger.LogWarning(ex, "Test email failed — To={To}", request.To);
            return Result<SendTestEmailResponse>.Success(new SendTestEmailResponse(false, Explain(ex.Message)));
        }
    }

    /// <summary>Adds a plain next step to the provider messages an admin meets most often (the raw text is kept).</summary>
    private static string Explain(string providerMessage)
    {
        if (providerMessage.Contains("Template not found", StringComparison.OrdinalIgnoreCase)
            || providerMessage.Contains("not_found", StringComparison.OrdinalIgnoreCase))
            return providerMessage
                + " — Resend has no published template with that alias or ID in the account of this API key. "
                + "In Resend open Templates, copy the template ID (or set an Alias on it), make sure it is published, "
                + "and use an API key from the same account. The display name is not what the API uses.";
        if (providerMessage.Contains("restricted_api_key", StringComparison.OrdinalIgnoreCase))
            return providerMessage + " — this key can only send; the action needs a full-access key.";
        return providerMessage;
    }
}
