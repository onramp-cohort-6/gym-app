using Core.Application.Common.Cqrs;
using Core.Application.Features.Webhooks.Common;
using Core.Domain.Webhooks;

namespace Core.Application.Features.Webhooks.Queries.GetWebhookDeliveries;

/// <summary>The delivery log of one endpoint, newest first, optionally filtered by status (Pending, Succeeded, DeadLetter).
/// Page size 1-100. Platform admin or Admin-level member.</summary>
public sealed record GetWebhookDeliveriesQuery(Guid WorkspaceId, Guid WebhookId, WebhookDeliveryStatus? Status = null, int Page = 1, int PageSize = 20)
    : IQuery<PagedWebhookDeliveriesResponse>;
