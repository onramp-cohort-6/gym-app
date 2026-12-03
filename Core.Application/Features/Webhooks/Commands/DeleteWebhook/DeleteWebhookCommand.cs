using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Webhooks.Commands.DeleteWebhook;

/// <summary>Deletes an endpoint together with its deliveries and attempts (cascade). Platform admin or Admin-level member.</summary>
public sealed record DeleteWebhookCommand(Guid WorkspaceId, Guid WebhookId) : ICommand;
