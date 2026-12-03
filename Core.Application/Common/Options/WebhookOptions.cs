namespace Core.Application.Common.Options;

/// <summary>
/// Outbound webhook settings (<c>Webhooks:*</c>). The defaults are the production-safe values; the two switches
/// that relax the SSRF rules exist for local development and the test suite only.
/// </summary>
public sealed class WebhookOptions
{
    public const string SectionName = "Webhooks";

    /// <summary>Allow <c>http://</c> targets. Off by default (HTTPS only); <c>appsettings.Development.json</c> turns it on.</summary>
    public bool AllowInsecureHttp { get; init; }

    /// <summary>Allow loopback/private/link-local targets. Off by default and never meant for a deployed
    /// environment; the integration tests use it to reach their in-process fake receiver.</summary>
    public bool AllowPrivateNetworks { get; init; }

    /// <summary>Total time one delivery request may take (connect + send + read), in seconds.</summary>
    public int TimeoutSeconds { get; init; } = 10;

    /// <summary>Attempts per delivery (the first send plus retries) before it is dead-lettered. The backoff between them is
    /// 1 min, 5 min, 30 min, 2 h, 6 h.</summary>
    public int MaxAttempts { get; init; } = 6;

    /// <summary>Endpoints one workspace may register.</summary>
    public int MaxSubscriptionsPerWorkspace { get; init; } = 10;

    /// <summary>Waiting deliveries one endpoint may have; newer events are dropped (and logged) beyond it.</summary>
    public int MaxPendingDeliveriesPerSubscription { get; init; } = 1000;

    /// <summary>Largest request body we send. An oversized event keeps its envelope and loses its details.</summary>
    public int MaxPayloadBytes { get; init; } = 65_536;

    /// <summary>How much of a response body is kept in the attempt log.</summary>
    public int MaxResponseSnippetBytes { get; init; } = 2_048;

    /// <summary>Consecutive dead-lettered deliveries after which an endpoint is disabled automatically.</summary>
    public int AutoDisableAfterFailures { get; init; } = 10;

    /// <summary>Finished deliveries (and their attempts) are deleted after this many days; 0 keeps them forever.</summary>
    public int DeliveryRetentionDays { get; init; } = 30;

    /// <summary>"Send test event" calls allowed per endpoint per minute.</summary>
    public int TestEventsPerMinute { get; init; } = 5;

    /// <summary>Due deliveries one dispatcher run picks up.</summary>
    public int DispatchBatchSize { get; init; } = 50;

    /// <summary>How long a worker holds a claimed delivery before another worker may take it over.</summary>
    public int ClaimLeaseSeconds { get; init; } = 120;
}
