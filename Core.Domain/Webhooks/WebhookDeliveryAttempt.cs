using Core.Domain.Common;

namespace Core.Domain.Webhooks;

/// <summary>One HTTP attempt of a <see cref="WebhookDelivery"/>: what we got back (or why we got nothing).</summary>
public sealed class WebhookDeliveryAttempt : Entity
{
    public Guid WebhookDeliveryId { get; set; }
    public WebhookDelivery Delivery { get; set; } = null!;

    /// <summary>1-based attempt number.</summary>
    public int AttemptNumber { get; set; }

    public DateTimeOffset AttemptedAt { get; set; }
    public long DurationMs { get; set; }

    /// <summary>HTTP status code; null when no response arrived (DNS, timeout, refused target, TLS).</summary>
    public int? StatusCode { get; set; }

    /// <summary>Failure description; null for a 2xx.</summary>
    public string? Error { get; set; }

    /// <summary>First part of the response body (capped), for diagnosing a failing receiver.</summary>
    public string? ResponseSnippet { get; set; }
}
