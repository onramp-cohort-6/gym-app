using Core.Domain.Jobs;

namespace Core.Application.Common.Interfaces.Repositories;

public sealed record JobRunListItem(
    Guid Id,
    JobRunStatus Status,
    DateTimeOffset ScheduledAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    Guid? TriggeredBy,
    string? TriggeredByName,
    string? Error,
    int? ProgressPercent,
    int? ProcessedItems,
    int? TotalItems,
    string? ProgressMessage,
    long? DurationMs,
    int LogCount);

public sealed record JobSummary(
    JobDefinition Definition,
    JobRunListItem? LatestRun,
    int TotalRuns,
    int SucceededRuns,
    int FailedRuns,
    long? AverageDurationMs,
    DateTimeOffset? LastSucceededAt,
    DateTimeOffset? LastFailedAt);

public sealed record JobRunWithDefinition(
    JobRunListItem Run,
    string JobKey,
    string JobName);

public interface IJobRepository
{
    Task<List<JobSummary>> GetSummariesAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken);
    Task<List<JobDefinition>> GetDefinitionsForSchedulingAsync(CancellationToken cancellationToken);
    Task<JobDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<JobDefinition?> GetByKeyAsync(string key, CancellationToken cancellationToken);
    Task<JobDefinition?> GetByKeyForUpdateAsync(string key, CancellationToken cancellationToken);
    Task<(List<JobRunListItem> Items, int TotalCount)> GetRunsAsync(
        Guid definitionId,
        JobRunStatus? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
    Task<JobRunWithDefinition?> GetRunByIdAsync(Guid runId, CancellationToken cancellationToken);
    Task<(List<JobRunLog> Items, long LastSequence, bool HasMore, JobRunStatus RunStatus)> GetRunLogsAsync(
        Guid runId,
        long afterSequence,
        int take,
        JobLogLevel? minLevel,
        CancellationToken cancellationToken);
    Task<List<JobRunLog>> GetAllRunLogsAsync(Guid runId, JobLogLevel? minLevel, CancellationToken cancellationToken);
    Task<(int Deleted, IReadOnlyCollection<Guid> RunIds)> DeleteRunLogsOlderThanAsync(Guid definitionId, DateTimeOffset cutoff, int batchSize, CancellationToken cancellationToken);
    Task<int> CountActiveDefinitionsAsync(CancellationToken cancellationToken);
    /// <summary>True while a run for this definition is Scheduled or Running — used to refuse
    /// a second manual trigger (e.g. the cutover).</summary>
    Task<bool> HasActiveRunAsync(Guid definitionId, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task CreateScheduledRunAsync(JobRun run, CancellationToken cancellationToken);
}
