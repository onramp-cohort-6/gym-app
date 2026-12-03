using Core.Domain.Jobs;

namespace Core.Application.Common.Interfaces;

public sealed record JobRunLogEventItem(
    long Sequence,
    DateTimeOffset Timestamp,
    long ElapsedMs,
    JobLogLevel Level,
    string Message,
    string? Source,
    object? Data,
    string? Exception);

public interface IJobRunEventPublisher
{
    Task StatusChangedAsync(Guid runId, string jobKey, JobRunStatus status, DateTimeOffset? startedAt, DateTimeOffset? completedAt, string? error, CancellationToken cancellationToken = default);
    Task ProgressChangedAsync(Guid runId, int? progressPercent, int? processedItems, int? totalItems, string? progressMessage, CancellationToken cancellationToken = default);
    Task LogsAppendedAsync(Guid runId, IReadOnlyList<JobRunLogEventItem> items, CancellationToken cancellationToken = default);
}
