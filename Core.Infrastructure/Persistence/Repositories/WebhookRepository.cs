using Core.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Webhooks;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class WebhookRepository(CoreDbContext dbContext) : IWebhookRepository
{
    public Task<List<WebhookSubscription>> GetByWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default) =>
        dbContext.WebhookSubscriptions.AsNoTracking()
            .Where(s => s.WorkspaceId == workspaceId)
            .OrderBy(s => s.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<WebhookSubscription?> GetByIdAsync(Guid workspaceId, Guid webhookId, CancellationToken cancellationToken = default) =>
        dbContext.WebhookSubscriptions.FirstOrDefaultAsync(s => s.Id == webhookId && s.WorkspaceId == workspaceId, cancellationToken);

    public Task<int> CountByWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default) =>
        dbContext.WebhookSubscriptions.CountAsync(s => s.WorkspaceId == workspaceId, cancellationToken);

    public void Add(WebhookSubscription subscription) => dbContext.WebhookSubscriptions.Add(subscription);

    public void Remove(WebhookSubscription subscription) => dbContext.WebhookSubscriptions.Remove(subscription);

    public async Task<List<WebhookSubscription>> GetEnabledForEventAsync(Guid workspaceId, string eventType, CancellationToken cancellationToken = default)
    {
        // A workspace has at most a handful of endpoints (capped), so the event-type filter runs in memory.
        var enabled = await dbContext.WebhookSubscriptions.AsNoTracking()
            .Where(s => s.WorkspaceId == workspaceId && s.IsEnabled)
            .ToListAsync(cancellationToken);
        return enabled.Where(s => s.EventTypes.Contains(eventType)).ToList();
    }

    public Task<int> CountPendingAsync(Guid webhookId, CancellationToken cancellationToken = default) =>
        dbContext.WebhookDeliveries.CountAsync(
            d => d.WebhookSubscriptionId == webhookId && d.Status == WebhookDeliveryStatus.Pending, cancellationToken);

    public Task<int> CountTestDeliveriesSinceAsync(Guid webhookId, DateTimeOffset since, CancellationToken cancellationToken = default) =>
        dbContext.WebhookDeliveries.CountAsync(
            d => d.WebhookSubscriptionId == webhookId && d.IsTest && d.CreatedAt >= since, cancellationToken);

    public void AddDelivery(WebhookDelivery delivery) => dbContext.WebhookDeliveries.Add(delivery);

    public void DiscardUnsavedDeliveries()
    {
        foreach (var entry in dbContext.ChangeTracker.Entries<WebhookDelivery>().Where(e => e.State == EntityState.Added).ToList())
            entry.State = EntityState.Detached;
    }

    public async Task<(List<WebhookDelivery> Items, int TotalCount)> GetDeliveriesAsync(
        Guid webhookId, WebhookDeliveryStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = dbContext.WebhookDeliveries.AsNoTracking().Where(d => d.WebhookSubscriptionId == webhookId);
        if (status is { } s)
            query = query.Where(d => d.Status == s);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(d => d.CreatedAt)
            .Skip(PageRequest.SkipFor(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<WebhookDelivery?> GetDeliveryAsync(Guid webhookId, Guid deliveryId, CancellationToken cancellationToken = default) =>
        dbContext.WebhookDeliveries.AsNoTracking()
            .Include(d => d.Attempts)
            .FirstOrDefaultAsync(d => d.Id == deliveryId && d.WebhookSubscriptionId == webhookId, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
