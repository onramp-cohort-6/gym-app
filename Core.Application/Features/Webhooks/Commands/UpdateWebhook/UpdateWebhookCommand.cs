using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Commands.UpdateWebhook;

/// <summary>
/// Replaces an endpoint's name, URL, event types and enabled flag. A changed URL, or turning the endpoint on, is checked against
/// the SSRF rules again; turning it on also clears an automatic-disable reason and the failure streak. The secret is untouched
/// (use rotate).
/// </summary>
public sealed record UpdateWebhookCommand(
    Guid WorkspaceId, Guid WebhookId, string Name, string Url, IReadOnlyList<string> EventTypes, bool IsEnabled)
    : ICommand<WebhookResponse>;
