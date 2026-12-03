using Core.Domain.Common;

namespace Core.Domain.Webhooks;

public enum WebhookDeliveryStatus
{
    /// <summary>Waiting for its first attempt or for the next retry (<see cref="WebhookDelivery.NextAttemptAt"/>).</summary>
    Pending = 1,

    /// <summary>The endpoint answered with a 2xx.</summary>
    Succeeded = 2,

    /// <summary>Gave up: attempts exhausted, or the target was refused by the SSRF guard. Kept as the dead-letter record.</summary>
    DeadLetter = 3
}

/// <summary>
/// One event addressed to one subscription. The payload is stored as sent so every retry carries the same
/// body (only the timestamp and signature are fresh). The row is the durable outbox: the background job engine
/// delivers it, and the row records the outcome.
/// </summary>
public sealed class WebhookDelivery : Entity
{
    public Guid WebhookSubscriptionId { get; set; }
    public WebhookSubscription Subscription { get; set; } = null!;

    /// <summary>Denormalised so deliveries can be purged or listed without joining the subscription.</summary>
    public Guid WorkspaceId { get; set; }

    /// <summary>The event id inside the payload; identical for every subscription that received the same event.</summary>
    public Guid EventId { get; set; }

    public string EventType { get; set; } = null!;

    /// <summary>The exact JSON body that is POSTed.</summary>
    public string Payload { get; set; } = null!;

    public WebhookDeliveryStatus Status { get; set; } = WebhookDeliveryStatus.Pending;

    /// <summary>True for the "send test event" action: one attempt only, never counted against the endpoint's health.</summary>
    public bool IsTest { get; set; }

    public int AttemptCount { get; set; }

    /// <summary>When the next attempt is due while <see cref="Status"/> is Pending; null once finished.</summary>
    public DateTimeOffset? NextAttemptAt { get; set; }

    /// <summary>Claim lease: a worker that picked the delivery up holds it until this moment, so two workers never send it twice.</summary>
    public DateTimeOffset? LockedUntil { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }

    public int? LastStatusCode { get; set; }
    public string? LastError { get; set; }
    public long? LastDurationMs { get; set; }

    public List<WebhookDeliveryAttempt> Attempts { get; set; } = [];
}
