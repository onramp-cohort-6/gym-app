namespace Core.Application.Common.Options;

/// <summary>Delivery settings of the notification outbox (<c>NotificationOutbox:*</c>): WhatsApp messages for notifications.</summary>
public sealed class NotificationOutboxOptions
{
    public const string SectionName = "NotificationOutbox";

    /// <summary>Attempts per message (the first send plus retries) before it is dead-lettered. The backoff between them is
    /// 1 min, 5 min, 30 min, 2 h, 6 h.</summary>
    public int MaxAttempts { get; init; } = 5;

    /// <summary>Due messages one dispatcher run picks up.</summary>
    public int DispatchBatchSize { get; init; } = 100;

    /// <summary>How long a worker holds a claimed message before another worker may take it over.</summary>
    public int ClaimLeaseSeconds { get; init; } = 120;

    /// <summary>Finished messages (sent or dead-lettered) are deleted after this many days; 0 keeps them forever.</summary>
    public int RetentionDays { get; init; } = 30;

    /// <summary>Optional template overrides per <c>NotificationType</c> name (<c>Info</c>, <c>Warning</c>, ...); a missing or blank
    /// entry uses the built-in template. Placeholders: <c>{title}</c>, <c>{body}</c>, <c>{link}</c>, <c>{type}</c>.</summary>
    public Dictionary<string, string> WhatsAppTemplates { get; init; } = [];
}
