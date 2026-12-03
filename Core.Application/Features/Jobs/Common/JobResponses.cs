using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Jobs;

namespace Core.Application.Features.Jobs.Common;

public sealed record JobRunResponse(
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
    int LogCount)
{
    public static JobRunResponse From(JobRunListItem run) =>
        new(run.Id, run.Status, run.ScheduledAt, run.StartedAt, run.CompletedAt, run.TriggeredBy,
            run.TriggeredByName, run.Error, run.ProgressPercent, run.ProcessedItems, run.TotalItems,
            run.ProgressMessage, run.DurationMs, run.LogCount);
}

public sealed record JobSummaryResponse(
    string Key,
    string Name,
    string Description,
    string CronExpression,
    string CronDescription,
    string TimeZoneId,
    bool IsEnabled,
    DateTimeOffset? NextRunAt,
    JobRunResponse? LatestRun,
    int TotalRuns,
    int SucceededRuns,
    int FailedRuns);

public sealed record JobDetailResponse(
    string Key,
    string Name,
    string Description,
    string CronExpression,
    string CronDescription,
    string TimeZoneId,
    bool IsEnabled,
    int LogRetentionDays,
    int MaxLogLinesPerRun,
    List<DateTimeOffset> NextOccurrences,
    JobRunResponse? LatestRun,
    int TotalRuns,
    int SucceededRuns,
    int FailedRuns,
    long? AverageDurationMs,
    DateTimeOffset? LastSucceededAt,
    DateTimeOffset? LastFailedAt);

public sealed record PagedJobRunsResponse(List<JobRunResponse> Items, int Page, int PageSize, int TotalCount);

public sealed record TriggerJobResponse(Guid RunId);

public sealed record JobRunDetailResponse(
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
    int LogCount,
    string JobKey,
    string JobName);

public sealed record JobRunLogResponse(
    long Sequence,
    DateTimeOffset Timestamp,
    long ElapsedMs,
    JobLogLevel Level,
    string Message,
    string? Source,
    object? Data,
    string? Exception)
{
    public static JobRunLogResponse From(JobRunLog log) =>
        new(log.Sequence, log.Timestamp, log.ElapsedMs, log.Level, log.Message, log.Source,
            string.IsNullOrWhiteSpace(log.Data) ? null : System.Text.Json.JsonSerializer.Deserialize<object>(log.Data),
            log.Exception);
}

public sealed record JobRunLogsPageResponse(
    List<JobRunLogResponse> Items,
    long LastSequence,
    bool HasMore,
    JobRunStatus RunStatus);

public sealed record DescribeCronResponse(
    bool IsValid,
    string? Description,
    List<DateTimeOffset> NextOccurrences,
    string? Error);
