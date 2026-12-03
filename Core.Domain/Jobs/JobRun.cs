using Core.Domain.Common;

namespace Core.Domain.Jobs;

public enum JobRunStatus
{
    Scheduled = 1,
    Running = 2,
    Succeeded = 3,
    Failed = 4
}

public sealed class JobRun : Entity
{
    public Guid JobDefinitionId { get; set; }
    public JobDefinition? JobDefinition { get; set; }
    public JobRunStatus Status { get; set; } = JobRunStatus.Scheduled;
    public DateTimeOffset ScheduledAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid? TriggeredBy { get; set; }
    public string? Error { get; set; }
    public int? ProgressPercent { get; set; }
    public string? ProgressMessage { get; set; }
    public int? ProcessedItems { get; set; }
    public int? TotalItems { get; set; }
    public int LogCount { get; set; }
}
