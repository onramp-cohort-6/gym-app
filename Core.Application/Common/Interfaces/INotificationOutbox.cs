namespace Core.Application.Common.Interfaces;

/// <summary>Outcome of one outbox dispatcher run, for the job log.</summary>
public sealed record NotificationOutboxSummary(int Due, int Sent, int Retrying, int DeadLettered, int Skipped);

/// <summary>Hands the outbox to the background job engine for an immediate dispatch run (instead of waiting for the next minute).</summary>
public interface INotificationOutboxScheduler
{
    void EnqueueDispatch();
}

/// <summary>
/// Sends the rows of the notification outbox. Used by the immediate Hangfire job and by the tracked
/// <c>NotificationOutboxDispatch</c> job (every minute), which also purges finished rows.
/// </summary>
public interface INotificationOutboxProcessor
{
    /// <summary>Attempts every due Pending message (up to the batch size). A failed message is rescheduled with backoff or dead-lettered; this never throws for a delivery failure.</summary>
    Task<NotificationOutboxSummary> ProcessDueAsync(CancellationToken cancellationToken = default);

    /// <summary>Deletes finished messages older than the retention window; returns how many.</summary>
    Task<int> PurgeOldAsync(CancellationToken cancellationToken = default);
}
