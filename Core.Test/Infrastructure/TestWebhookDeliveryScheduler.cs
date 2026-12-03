using Core.Application.Common.Interfaces;

namespace Core.Test.Infrastructure;

/// <summary>
/// Test double for <see cref="IWebhookDeliveryScheduler"/>: remembers which deliveries were handed to the job engine instead of
/// enqueueing them in Hangfire (which is not started by <see cref="IntegrationTestBase"/>). Tests then run the processor
/// themselves, so every delivery is sent exactly when the test says so.
/// </summary>
public sealed class TestWebhookDeliveryScheduler : IWebhookDeliveryScheduler
{
    /// <summary>The delivery ids that were enqueued, in order.</summary>
    public List<Guid> Enqueued { get; } = [];

    /// <inheritdoc />
    public void Enqueue(Guid deliveryId) => Enqueued.Add(deliveryId);
}
