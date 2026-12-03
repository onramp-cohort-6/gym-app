using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Options;
using Core.Application.Common.Webhooks;
using Core.Domain.Webhooks;

namespace Core.Infrastructure.Webhooks;

public sealed class WebhookEventPublisher(
    IWebhookRepository repository,
    IWebhookDeliveryScheduler scheduler,
    IOptions<WebhookOptions> options,
    ILogger<WebhookEventPublisher> logger) : IWebhookEventPublisher
{
    public async Task PublishFromActivityAsync(
        Guid workspaceId, string entityType, Guid entityId, string action, Guid? performedBy, string? metadata,
        CancellationToken cancellationToken = default)
    {
        var eventType = WebhookEventCatalog.FromActivity(entityType, action);
        if (eventType is null)
            return;

        var created = new List<Guid>();
        try
        {
            var subscriptions = await repository.GetEnabledForEventAsync(workspaceId, eventType, cancellationToken);
            if (subscriptions.Count == 0)
                return;

            var now = DateTimeOffset.UtcNow;
            var eventId = Guid.NewGuid();
            var payload = WebhookPayload.Build(
                eventId, eventType, now, workspaceId, entityType, entityId, action, performedBy, metadata, options.Value.MaxPayloadBytes);

            foreach (var subscription in subscriptions)
            {
                if (await repository.CountPendingAsync(subscription.Id, cancellationToken) >= options.Value.MaxPendingDeliveriesPerSubscription)
                {
                    logger.LogWarning(
                        "Webhook event dropped — endpoint {WebhookId} has too many waiting deliveries. EventType={EventType}",
                        subscription.Id, eventType);
                    continue;
                }

                var delivery = new WebhookDelivery
                {
                    Id = Guid.NewGuid(),
                    WebhookSubscriptionId = subscription.Id,
                    WorkspaceId = workspaceId,
                    EventId = eventId,
                    EventType = eventType,
                    Payload = payload,
                    Status = WebhookDeliveryStatus.Pending,
                    NextAttemptAt = now,
                    CreatedAt = now,
                };
                repository.AddDelivery(delivery);
                created.Add(delivery.Id);
            }

            if (created.Count == 0)
                return;
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // An event that cannot be queued must never fail the action that produced it.
            logger.LogError(ex, "Webhook event could not be queued. EventType={EventType} WorkspaceId={WorkspaceId}", eventType, workspaceId);
            repository.DiscardUnsavedDeliveries();
            return;
        }

        foreach (var id in created)
        {
            try { scheduler.Enqueue(id); }
            catch (Exception ex)
            {
                // The row is durable: the per-minute dispatcher job picks it up.
                logger.LogWarning(ex, "Webhook delivery {DeliveryId} could not be handed to the job engine; the dispatcher will send it.", id);
            }
        }
    }
}
