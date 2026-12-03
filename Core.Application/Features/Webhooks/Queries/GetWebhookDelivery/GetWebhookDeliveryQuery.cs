using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;

namespace Core.Application.Features.Webhooks.Queries.GetWebhookDelivery;

/// <summary>One delivery with the exact payload that was sent and every attempt (status code, error, response snippet).
/// Platform admin or Admin-level member.</summary>
public sealed record GetWebhookDeliveryQuery(Guid WorkspaceId, Guid WebhookId, Guid DeliveryId) : IQuery<WebhookDeliveryDetailResponse>;
