using Core.Application.Common.Interfaces;

namespace Core.Test.Infrastructure;

/// <summary>
/// Test double for <see cref="IJobScheduler"/>: remembers the last job that was enqueued instead of handing it to
/// Hangfire, so tests can assert what a manual trigger queued without running anything.
/// </summary>
public sealed class TestJobScheduler : IJobScheduler
{
    /// <summary>The key of the last enqueued job, or null when nothing was enqueued.</summary>
    public string? Key { get; private set; }

    /// <summary>The run id of the last enqueued job, or null when nothing was enqueued.</summary>
    public Guid? RunId { get; private set; }

    /// <inheritdoc />
    public void Enqueue(string key, Guid runId)
    {
        Key = key;
        RunId = runId;
    }
}
