using Core.Domain.Jobs;

namespace Core.Application.Common.Interfaces;

public interface IJobExecutionContext
{
    Guid RunId { get; }
    void Log(JobLogLevel level, string message, object? data = null, Exception? ex = null, string? source = null);
    void ReportProgress(int processed, int total, string? message = null);
}

public interface IJobExecutionContextAccessor
{
    IJobExecutionContext Current { get; }
}
