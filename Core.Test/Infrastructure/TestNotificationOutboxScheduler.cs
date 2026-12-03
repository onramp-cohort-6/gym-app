using Core.Application.Common.Interfaces;

namespace Core.Test.Infrastructure;

/// <summary>
/// Test double for <see cref="INotificationOutboxScheduler"/>: counts the immediate dispatch requests instead of enqueueing them in
/// Hangfire (which is not started by <see cref="IntegrationTestBase"/>). Tests then run the processor themselves.
/// </summary>
public sealed class TestNotificationOutboxScheduler : INotificationOutboxScheduler
{
    /// <summary>How many immediate dispatch runs were requested.</summary>
    public int DispatchRequests { get; private set; }

    /// <inheritdoc />
    public void EnqueueDispatch() => DispatchRequests++;
}
