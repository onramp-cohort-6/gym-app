using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhook;

/// <summary>One webhook endpoint of the workspace, without its secret. Platform admin or Admin-level member.</summary>
public sealed record GetWebhookQuery(Guid WorkspaceId, Guid WebhookId) : IQuery<WebhookResponse>;
