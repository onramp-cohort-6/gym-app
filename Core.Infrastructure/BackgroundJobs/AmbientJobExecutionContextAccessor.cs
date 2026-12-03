using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;

namespace Core.Infrastructure.BackgroundJobs;

internal sealed class AmbientJobExecutionContextAccessor : IJobExecutionContextAccessor
{
    private static readonly NoOpJobExecutionContext NoOp = new();
    private static readonly AsyncLocal<IJobExecutionContext?> CurrentSlot = new();

    public IJobExecutionContext Current => CurrentSlot.Value ?? NoOp;

    public static IDisposable Push(IJobExecutionContext context)
    {
        var previous = CurrentSlot.Value;
        CurrentSlot.Value = context;
        return new PopWhenDisposed(previous);
    }

    private sealed class PopWhenDisposed(IJobExecutionContext? previous) : IDisposable
    {
        public void Dispose() => CurrentSlot.Value = previous;
    }

    private sealed class NoOpJobExecutionContext : IJobExecutionContext
    {
        public Guid RunId => Guid.Empty;

        public void Log(JobLogLevel level, string message, object? data = null, Exception? ex = null, string? source = null)
        {
            _ = (level, message, data, ex, source);
        }

        public void ReportProgress(int processed, int total, string? message = null)
        {
            _ = (processed, total, message);
        }
    }
}
