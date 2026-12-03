using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Commands.CreateWebhook;

/// <summary>
/// Registers an endpoint for a workspace. The URL is checked against the SSRF rules (HTTPS, public addresses only) and a signing
/// secret is generated; the response is the only time the plain secret is ever returned. Platform admin or Admin-level member.
/// </summary>
public sealed record CreateWebhookCommand(Guid WorkspaceId, string Name, string Url, IReadOnlyList<string> EventTypes)
    : ICommand<WebhookWithSecretResponse>;
