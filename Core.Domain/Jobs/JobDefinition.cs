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
    public static readonly Guid ShopReservationExpiryId = Guid.Parse("00000000-0000-0000-0000-000000001975");

    /// <summary>Counts every finished gym-local week into the members' streaks (0 visits resets, 1-2 keep, 3+ add 1).</summary>
    public static readonly Guid PointsWeeklyStreakId = Guid.Parse("00000000-0000-0000-0000-000000001971");

    /// <summary>Pays the Comeback14 rule to members who return after 14 or more days away.</summary>
    public static readonly Guid PointsComebackId = Guid.Parse("00000000-0000-0000-0000-000000001972");

    /// <summary>Stores the ranking of each finished gym-local month as a leaderboard snapshot.</summary>
    public static readonly Guid PointsMonthlyCloseId = Guid.Parse("00000000-0000-0000-0000-000000001973");

    /// <summary>Checks that every member's stored balance equals the sum of their ledger rows.</summary>
    public static readonly Guid PointsLedgerCheckId = Guid.Parse("00000000-0000-0000-0000-000000001974");

    /// <summary>Runs the badge rules for every active member of every gym and awards the badges they now qualify for.</summary>
    public static readonly Guid PointsBadgeCheckId = Guid.Parse("00000000-0000-0000-0000-000000001976");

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
