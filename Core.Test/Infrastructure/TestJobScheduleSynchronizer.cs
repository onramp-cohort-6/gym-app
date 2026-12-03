using Core.Application.Common.Interfaces;

namespace Core.Test.Infrastructure;

/// <summary>
/// Test double for <see cref="IJobScheduleSynchronizer"/>: counts the sync calls instead of touching Hangfire,
/// so tests can assert that a schedule update re-synchronizes the recurring jobs.
/// </summary>
public sealed class TestJobScheduleSynchronizer : IJobScheduleSynchronizer
{
    /// <summary>How many times <see cref="SyncAsync"/> was called on this instance.</summary>
    public int SyncCount { get; private set; }

    /// <inheritdoc />
    public Task SyncAsync(CancellationToken cancellationToken = default)
    {
        SyncCount++;
        return Task.CompletedTask;
    }
}
