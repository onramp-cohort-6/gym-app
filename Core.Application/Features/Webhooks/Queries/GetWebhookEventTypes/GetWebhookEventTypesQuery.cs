using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhookEventTypes;

/// <summary>The catalog of event types an endpoint can subscribe to. Platform admin or Admin-level member.</summary>
public sealed record GetWebhookEventTypesQuery(Guid WorkspaceId) : IQuery<List<WebhookEventTypeResponse>>;
