using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;

namespace Core.Infrastructure.Services;

internal sealed class NullJobRunEventPublisher : IJobRunEventPublisher
{
    public Task StatusChangedAsync(Guid runId, string jobKey, JobRunStatus status, DateTimeOffset? startedAt, DateTimeOffset? completedAt, string? error, CancellationToken cancellationToken = default)
    {
        _ = (runId, jobKey, status, startedAt, completedAt, error, cancellationToken);
        return Task.CompletedTask;
    }

    public Task ProgressChangedAsync(Guid runId, int? progressPercent, int? processedItems, int? totalItems, string? progressMessage, CancellationToken cancellationToken = default)
    {
        _ = (runId, progressPercent, processedItems, totalItems, progressMessage, cancellationToken);
        return Task.CompletedTask;
    }

    public Task LogsAppendedAsync(Guid runId, IReadOnlyList<JobRunLogEventItem> items, CancellationToken cancellationToken = default)
    {
        _ = (runId, items, cancellationToken);
        return Task.CompletedTask;
    }
}
