using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhooks;

/// <summary>The workspace's webhook endpoints (oldest first), without secrets. Platform admin or Admin-level member.</summary>
public sealed record GetWebhooksQuery(Guid WorkspaceId) : IQuery<List<WebhookResponse>>;
