using Core.Domain.Common;

namespace Core.Domain.Jobs;

public sealed class JobDefinition : Entity
{
    /// <summary>Generic retention sweep: deletes each job's old per-run logs.</summary>
    public static readonly Guid JobRunLogRetentionId = Guid.Parse("00000000-0000-0000-0000-000000001903");

    /// <summary>Harmless sample job that writes a few log lines and progress, so the Jobs page has run logs to show.</summary>
    public static readonly Guid SampleHeartbeatId = Guid.Parse("00000000-0000-0000-0000-000000001920");

    /// <summary>Delivers due outbound webhook deliveries (first attempts that missed their immediate job, and every retry) and purges old ones.</summary>
    public static readonly Guid WebhookDeliveryDispatchId = Guid.Parse("00000000-0000-0000-0000-000000001930");

    /// <summary>Sends due notification-outbox messages (WhatsApp: first attempts that missed their immediate job, and every retry), dead-letters exhausted ones and purges old ones.</summary>
    public static readonly Guid NotificationOutboxDispatchId = Guid.Parse("00000000-0000-0000-0000-000000001940");

    /// <summary>Applies the self-service MFA resets (Plan.md Phase 8) whose delay has passed and that were not cancelled; idempotent, claims each request first.</summary>
    public static readonly Guid MfaResetCompletionId = Guid.Parse("00000000-0000-0000-0000-000000001950");

    /// <summary>Runs due domain events (OutboxEvents) through their registered handlers, retries with backoff, and purges old processed ones.</summary>
    public static readonly Guid DomainOutboxDispatchId = Guid.Parse("00000000-0000-0000-0000-000000001960");

    /// <summary>Validates and re-encodes uploaded images to Ready, and fails abandoned uploads.</summary>
    public static readonly Guid MediaProcessingId = Guid.Parse("00000000-0000-0000-0000-000000001970");

    /// <summary>Keep four weeks of sessions for every weekly series (M3.9-B).</summary>
    public static readonly Guid SessionSeriesExtendId = Guid.Parse("00000000-0000-0000-0000-000000001990");

    /// <summary>Remind members of an approved booking 24 hours and 1 hour before the start (M3.9-B).</summary>
    public static readonly Guid BookingRemindersId = Guid.Parse("00000000-0000-0000-0000-000000001991");

    /// <summary>After the day of a session, mark approved bookings without a check-in as no-show (M3.9-B).</summary>
    public static readonly Guid BookingNoShowId = Guid.Parse("00000000-0000-0000-0000-000000001992");

    /// <summary>Reject booking requests that were not answered before the session started (M3.9-B).</summary>
    public static readonly Guid BookingExpireRequestsId = Guid.Parse("00000000-0000-0000-0000-000000001993");

    /// <summary>Daily: finds the members who stopped coming (Comeback rules).</summary>
    public static readonly Guid ComebackScanId = Guid.Parse("00000000-0000-0000-0000-000000001980");

    public string Key { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string CronExpression { get; set; } = null!;
    public string TimeZoneId { get; set; } = "UTC";
    public bool IsEnabled { get; set; } = true;
    public int LogRetentionDays { get; set; } = 45;
    public int MaxLogLinesPerRun { get; set; } = 20_000;
}
