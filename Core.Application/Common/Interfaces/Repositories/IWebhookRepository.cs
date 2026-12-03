using Core.Domain.Webhooks;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IWebhookRepository
{
    Task<List<WebhookSubscription>> GetByWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default);
    Task<WebhookSubscription?> GetByIdAsync(Guid workspaceId, Guid webhookId, CancellationToken cancellationToken = default);
    Task<int> CountByWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default);
    void Add(WebhookSubscription subscription);
    void Remove(WebhookSubscription subscription);

    /// <summary>Enabled endpoints of the workspace subscribed to <paramref name="eventType"/>.</summary>
    Task<List<WebhookSubscription>> GetEnabledForEventAsync(Guid workspaceId, string eventType, CancellationToken cancellationToken = default);

    Task<int> CountPendingAsync(Guid webhookId, CancellationToken cancellationToken = default);
    Task<int> CountTestDeliveriesSinceAsync(Guid webhookId, DateTimeOffset since, CancellationToken cancellationToken = default);
    void AddDelivery(WebhookDelivery delivery);

    /// <summary>Detaches deliveries that were added but not saved, so a failed save cannot poison the rest of the request.</summary>
    void DiscardUnsavedDeliveries();

    Task<(List<WebhookDelivery> Items, int TotalCount)> GetDeliveriesAsync(
        Guid webhookId, WebhookDeliveryStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>One delivery with its attempts (oldest first); null when it does not belong to the endpoint.</summary>
    Task<WebhookDelivery?> GetDeliveryAsync(Guid webhookId, Guid deliveryId, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
