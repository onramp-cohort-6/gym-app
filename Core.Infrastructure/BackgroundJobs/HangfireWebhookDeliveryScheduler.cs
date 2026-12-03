using Core.Application.Common.Interfaces;
using Hangfire;

namespace Core.Infrastructure.BackgroundJobs;

/// <summary>Hands a webhook delivery to Hangfire for an immediate first attempt (<see cref="WebhookJobs.DeliverAsync"/>).</summary>
public sealed class HangfireWebhookDeliveryScheduler(IBackgroundJobClient client) : IWebhookDeliveryScheduler
{
    public void Enqueue(Guid deliveryId) => client.Enqueue<WebhookJobs>(job => job.DeliverAsync(deliveryId, CancellationToken.None));
}

/// <summary>
/// The immediate per-delivery Hangfire job. It is not a <c>JobDefinition</c>/<c>JobRun</c> (one tracked run per event would
/// bury the Jobs page): the <c>WebhookDeliveryDispatch</c> job is the tracked, observable one, and every delivery is tracked
/// on its own <c>WebhookDelivery</c> row with its attempts. The job never throws — a failed attempt is a recorded, retried delivery,
/// not a failed Hangfire job — so Hangfire's own retry is switched off.
/// </summary>
public sealed class WebhookJobs(IWebhookDeliveryProcessor processor)
{
    [AutomaticRetry(Attempts = 0)]
    public Task DeliverAsync(Guid deliveryId, CancellationToken cancellationToken) =>
        processor.ProcessAsync(deliveryId, cancellationToken);
}
