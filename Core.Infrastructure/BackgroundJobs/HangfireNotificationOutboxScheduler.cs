using Core.Application.Common.Interfaces;
using Hangfire;

namespace Core.Infrastructure.BackgroundJobs;

/// <summary>Hands the notification outbox to Hangfire for an immediate dispatch run (<see cref="NotificationOutboxJobs.DispatchAsync"/>).</summary>
public sealed class HangfireNotificationOutboxScheduler(IBackgroundJobClient client) : INotificationOutboxScheduler
{
    public void EnqueueDispatch() => client.Enqueue<NotificationOutboxJobs>(job => job.DispatchAsync(CancellationToken.None));
}

/// <summary>
/// The immediate outbox dispatch job. Like <see cref="WebhookJobs"/> it is not a <c>JobDefinition</c>/<c>JobRun</c>: the
/// <c>NotificationOutboxDispatch</c> job is the tracked, observable one, and every message records its own outcome on its outbox row.
/// The processor never throws for a delivery failure, so Hangfire's own retry is switched off.
/// </summary>
public sealed class NotificationOutboxJobs(INotificationOutboxProcessor processor)
{
    [AutomaticRetry(Attempts = 0)]
    public async Task DispatchAsync(CancellationToken cancellationToken) =>
        _ = await processor.ProcessDueAsync(cancellationToken);
}
