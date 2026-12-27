using Core.Application.Common.Interfaces;

namespace Core.Test.Infrastructure;

/// <summary>
/// Test double for <see cref="IMediaProcessingScheduler"/>: records the asset ids instead of enqueueing them in Hangfire.
/// </summary>
public sealed class TestMediaProcessingScheduler : IMediaProcessingScheduler
{
    public List<Guid> Enqueued { get; } = [];

    public void Enqueue(Guid assetId) => Enqueued.Add(assetId);
}
