using Core.Domain.Common;

namespace Core.Domain.Jobs;

public sealed class JobRunLog : Entity
{
    public Guid JobRunId { get; set; }
    public JobRun? JobRun { get; set; }
    public long Sequence { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public long ElapsedMs { get; set; }
    public JobLogLevel Level { get; set; }
    public string Message { get; set; } = null!;
    public string? Source { get; set; }
    public string? Data { get; set; }
    public string? Exception { get; set; }
}
