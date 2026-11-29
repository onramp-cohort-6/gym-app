using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Integrations.Commands.SendTestEmail;

/// <summary>
/// Fires an email immediately through the current <c>IEmailSender</c> — the same real-or-logging
/// implementation every other email in the app uses — for immediate pass/fail feedback from the
/// Integrations settings UI, per Plan.md Phase 13.
/// <para>
/// With <c>UseCodeTemplate</c> the message is the shared one-time-code template (sample code
/// <c>123456</c>) instead of <c>Subject</c>/<c>Body</c>: it proves the API key, the from-address
/// AND the published template alias in one send. Subject and Body are then ignored.
/// With <c>TemplateAlias</c> any published Resend template of the account is sent (optional
/// <c>Subject</c> and <c>Variables</c>), so the platform admin can try the templates saved on the
/// Integrations page.
/// </para>
/// </summary>
[RequiresCapability(Capability.SendTestEmail)]
public sealed record SendTestEmailCommand(
    Guid IntegrationId,
    string To,
    string? Subject,
    string? Body,
    bool UseCodeTemplate = false,
    string? TemplateAlias = null,
    IReadOnlyDictionary<string, string>? Variables = null) : ICommand<SendTestEmailResponse>;

public sealed record SendTestEmailResponse(bool Success, string? Error);
