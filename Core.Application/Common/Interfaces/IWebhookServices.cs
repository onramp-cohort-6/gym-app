using Core.Application.Common;

namespace Core.Application.Common.Interfaces;

/// <summary>Encrypts/decrypts <c>WebhookSubscription.SecretEncrypted</c> at rest — the same Data Protection mechanism
/// as <see cref="IAppIntegrationSecretProtector"/>, with its own purpose string so the key spaces never collide.</summary>
public interface IWebhookSecretProtector
{
    string Encrypt(string plaintextSecret);
    string Decrypt(string encryptedSecret);
}

/// <summary>
/// The SSRF check for a webhook target at configure time: absolute URL, HTTPS (HTTP only when allowed by
/// <c>Webhooks:AllowInsecureHttp</c>), no credentials in the URL, not a local host name, and every address the host
/// resolves to must be public (no loopback, private, link-local, cloud-metadata, multicast or reserved range). The same address
/// rules are enforced again at connect time on every delivery.
/// </summary>
public interface IWebhookUrlGuard
{
    Task<Result> ValidateAsync(string url, CancellationToken cancellationToken = default);
}

/// <summary>
/// Turns a business event into queued deliveries: every enabled endpoint of the workspace subscribed to the event type
/// gets one <c>WebhookDelivery</c> row (the durable outbox) and an immediate delivery job. Never throws — an event that
/// cannot be queued is logged and dropped; it must never fail the action that caused it.
/// </summary>
public interface IWebhookEventPublisher
{
    /// <summary>Publishes the event for an activity-log entry; does nothing when that entry is not a webhook event.</summary>
    Task PublishFromActivityAsync(
        Guid workspaceId, string entityType, Guid entityId, string action, Guid? performedBy, string? metadata,
        CancellationToken cancellationToken = default);
}

/// <summary>Hands a delivery to the background job engine for an immediate first attempt.</summary>
public interface IWebhookDeliveryScheduler
{
    void Enqueue(Guid deliveryId);
}

/// <summary>Outcome of one dispatcher run, for the job log.</summary>
public sealed record WebhookDispatchSummary(int Due, int Succeeded, int Retrying, int DeadLettered, int Skipped);

/// <summary>Sends deliveries. Used by the immediate Hangfire job, the tracked dispatcher job and the "send test event" action.</summary>
public interface IWebhookDeliveryProcessor
{
    /// <summary>Attempts one delivery if it is due and not claimed by another worker. Never throws for a delivery failure — the outcome is recorded on the row.</summary>
    Task ProcessAsync(Guid deliveryId, CancellationToken cancellationToken = default);

    /// <summary>Attempts every due Pending delivery (up to the batch size).</summary>
    Task<WebhookDispatchSummary> ProcessDueAsync(CancellationToken cancellationToken = default);

    /// <summary>Deletes finished deliveries older than the retention window; returns how many.</summary>
    Task<int> PurgeOldAsync(CancellationToken cancellationToken = default);
}
