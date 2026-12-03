using System.Text.Json;
using Core.Application.Common.Interfaces;
using Core.Domain.Jobs;
using Core.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace Core.Infrastructure.BackgroundJobs;

public sealed class TrackedJobExecutor(
    CoreDbContext db,
    IDbContextFactory<CoreDbContext> dbFactory,
    IJobRunEventPublisher publisher,
    ILogger<TrackedJobExecutor> logger) : IJobRunner
{
    public async Task ExecuteAsync(Guid definitionId, Func<CancellationToken, Task> job, Guid? runId = null, CancellationToken cancellationToken = default)
    {
        var definition = await db.JobDefinitions.AsNoTracking().SingleAsync(d => d.Id == definitionId, cancellationToken);
        var run = runId is null ? null : await db.JobRuns.FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);
        if (runId is not null && run is null) throw new InvalidOperationException("Job run not found.");
        if (run is null)
        {
            run = new JobRun { Id = Guid.NewGuid(), JobDefinitionId = definitionId, ScheduledAt = DateTimeOffset.UtcNow };
            db.JobRuns.Add(run);
            await db.SaveChangesAsync(cancellationToken);
        }
        if (run.JobDefinitionId != definitionId) throw new InvalidOperationException("Job run does not match definition.");
        if (run.Status == JobRunStatus.Succeeded) return;

        var id = run.Id;
        var start = DateTimeOffset.UtcNow;
        // A retried run keeps its earlier attempts' log rows — continue the sequence so the
        // (JobRunId, Sequence) unique index doesn't reject this attempt's first flush.
        var lastSequence = await db.JobRunLogs.AsNoTracking()
            .Where(l => l.JobRunId == id)
            .MaxAsync(l => (long?)l.Sequence, cancellationToken) ?? 0;
        var context = new BufferedContext(id, start, definition.MaxLogLinesPerRun, lastSequence);
        using var ambient = AmbientJobExecutionContextAccessor.Push(context);
        using var logContext = LogContext.PushProperty("JobRunId", id);
        context.Log(JobLogLevel.Information, run.TriggeredBy is null ? "Queued by scheduler." : $"Queued manually by {run.TriggeredBy}.", source: nameof(TrackedJobExecutor));
        run.Status = JobRunStatus.Running;
        run.StartedAt = start;
        run.CompletedAt = null;
        run.Error = null;
        run.ProgressPercent = 0;
        run.ProgressMessage = "Starting";
        run.ProcessedItems = 0;
        run.TotalItems = null;
        await db.SaveChangesAsync(cancellationToken);
        await PublishSafeAsync(() => publisher.StatusChangedAsync(id, definition.Key, run.Status, start, null, null, cancellationToken));
        context.Log(JobLogLevel.Information, "Run started.", source: nameof(TrackedJobExecutor));

        using var stop = new CancellationTokenSource();
        var flusher = FlushPeriodicallyAsync(id, context, stop.Token);
        Exception? failure = null;
        try
        {
            await job(cancellationToken);
            context.Complete();
            context.Log(JobLogLevel.Information, $"Run finished successfully in {(long)(DateTimeOffset.UtcNow - start).TotalMilliseconds} ms.", source: nameof(TrackedJobExecutor));
        }
        catch (Exception ex)
        {
            failure = ex;
            context.Log(JobLogLevel.Error, "Run failed.", ex: ex, source: nameof(TrackedJobExecutor));
            context.Log(JobLogLevel.Information, $"Run finished with failure in {(long)(DateTimeOffset.UtcNow - start).TotalMilliseconds} ms.", source: nameof(TrackedJobExecutor));
        }
        finally
        {
            stop.Cancel();
            try { await flusher; }
            catch (Exception ex) { logger.LogError(ex, "Job log background flush failed for {RunId}", id); }
            await FlushAsync(id, context, forceProgress: true, CancellationToken.None);
            db.ChangeTracker.Clear();
            await using var lifecycleDb = await dbFactory.CreateDbContextAsync(CancellationToken.None);
            var completed = await lifecycleDb.JobRuns.SingleAsync(r => r.Id == id, CancellationToken.None);
            completed.Status = failure is null ? JobRunStatus.Succeeded : JobRunStatus.Failed;
            completed.CompletedAt = DateTimeOffset.UtcNow;
            var error = failure?.ToString();
            completed.Error = error is { Length: > 2000 } ? error[..2000] : error;
            if (failure is null)
            {
                completed.ProgressPercent = 100;
                completed.ProgressMessage = "Completed";
            }
            await lifecycleDb.SaveChangesAsync(CancellationToken.None);
            await PublishSafeAsync(() => publisher.StatusChangedAsync(id, definition.Key, completed.Status, completed.StartedAt, completed.CompletedAt, completed.Error));
            await PublishSafeAsync(() => publisher.ProgressChangedAsync(id, completed.ProgressPercent, completed.ProcessedItems, completed.TotalItems, completed.ProgressMessage));
        }
        if (failure is not null)
        {
            logger.LogError(failure, "Tracked job failed. DefinitionId={DefinitionId}, RunId={RunId}", definitionId, id);
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private async Task FlushPeriodicallyAsync(Guid runId, BufferedContext context, CancellationToken stop)
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                await context.WaitForFlushAsync(stop);
                await FlushAsync(runId, context, forceProgress: false, CancellationToken.None);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    }

    private async Task FlushAsync(Guid runId, BufferedContext context, bool forceProgress, CancellationToken cancellationToken)
    {
        var lines = context.TakeLogs(100);
        var progress = context.TakeProgress(forceProgress);
        if (lines.Count == 0 && progress is null) return;
        await using var logDb = await dbFactory.CreateDbContextAsync(cancellationToken);
        if (lines.Count > 0)
            logDb.JobRunLogs.AddRange(lines);
        var run = await logDb.JobRuns.SingleAsync(r => r.Id == runId, cancellationToken);
        if (lines.Count > 0) run.LogCount = (int)lines[^1].Sequence;
        if (progress is not null)
        {
            run.ProgressPercent = progress.Percent;
            run.ProcessedItems = progress.Processed;
            run.TotalItems = progress.Total;
            run.ProgressMessage = progress.Message;
        }
        try { await logDb.SaveChangesAsync(cancellationToken); }
        catch
        {
            context.ReturnLogs(lines);
            throw;
        }
        if (lines.Count > 0)
        {
            await PublishSafeAsync(() => publisher.LogsAppendedAsync(runId,
                lines.Select(l => new JobRunLogEventItem(l.Sequence, l.Timestamp, l.ElapsedMs, l.Level, l.Message,
                    l.Source, l.Data is null ? null : JsonSerializer.Deserialize<JsonElement>(l.Data), l.Exception)).ToArray(), cancellationToken));
        }
        if (progress is not null)
            await PublishSafeAsync(() => publisher.ProgressChangedAsync(runId, progress.Percent, progress.Processed, progress.Total, progress.Message, cancellationToken));
        if (context.PendingLogCount >= 100)
            await FlushAsync(runId, context, forceProgress: false, cancellationToken);
    }

    private async Task PublishSafeAsync(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) { logger.LogWarning(ex, "Job run event delivery failed."); }
    }

    private sealed class BufferedContext(Guid runId, DateTimeOffset startedAt, int maxLines, long lastSequence) : IJobExecutionContext
    {
        private readonly object _gate = new();
        private readonly Queue<JobRunLog> _pending = new();
        private readonly SemaphoreSlim _flushRequested = new(0, 1);
        private long _nextSequence = lastSequence + 1;
        private int _accepted;
        private bool _truncated;
        private Progress? _progress;
        private int? _persistedPercent;
        private DateTimeOffset _lastProgressWrite = DateTimeOffset.MinValue;

        public Guid RunId => runId;
        public int PendingLogCount { get { lock (_gate) return _pending.Count; } }
        public async Task WaitForFlushAsync(CancellationToken cancellationToken) =>
            await _flushRequested.WaitAsync(TimeSpan.FromMilliseconds(500), cancellationToken);

        public void Log(JobLogLevel level, string message, object? data = null, Exception? ex = null, string? source = null)
        {
            lock (_gate)
            {
                if (_truncated) return;
                if (_accepted == maxLines)
                {
                    Enqueue(JobLogLevel.Warning, $"Log truncated after {maxLines} lines.", null, null, nameof(TrackedJobExecutor));
                    _truncated = true;
                    return;
                }
                Enqueue(level, message, data, ex, source);
                _accepted++;
            }
        }

        private void Enqueue(JobLogLevel level, string message, object? data, Exception? ex, string? source)
        {
            var now = DateTimeOffset.UtcNow;
            _pending.Enqueue(new JobRunLog
            {
                Id = Guid.NewGuid(), JobRunId = runId, Sequence = _nextSequence++, Timestamp = now,
                ElapsedMs = Math.Max(0, (long)(now - startedAt).TotalMilliseconds), Level = level,
                Message = message, Source = source, Data = data is null ? null : JsonSerializer.Serialize(data), Exception = ex?.ToString()
            });
            if (_pending.Count >= 100 && _flushRequested.CurrentCount == 0) _flushRequested.Release();
        }

        public void ReportProgress(int processed, int total, string? message = null)
        {
            lock (_gate)
            {
                var safeTotal = Math.Max(0, total);
                var safeProcessed = Math.Max(0, processed);
                _progress = new Progress(safeTotal == 0 ? 0 : Math.Clamp((int)Math.Round((double)safeProcessed * 100 / safeTotal), 0, 100),
                    safeProcessed, safeTotal, message is { Length: > 500 } ? message[..500] : message);
            }
        }

        public List<JobRunLog> TakeLogs(int take)
        {
            lock (_gate)
            {
                var batch = new List<JobRunLog>(Math.Min(take, _pending.Count));
                while (batch.Count < take && _pending.TryDequeue(out var line)) batch.Add(line);
                return batch;
            }
        }

        public void ReturnLogs(List<JobRunLog> lines)
        {
            lock (_gate)
            {
                var remaining = _pending.ToList();
                _pending.Clear();
                foreach (var line in lines) _pending.Enqueue(line);
                foreach (var line in remaining) _pending.Enqueue(line);
            }
        }

        public void Complete()
        {
            lock (_gate) _progress = new Progress(100, _progress?.Processed, _progress?.Total, "Completed");
        }

        public Progress? TakeProgress(bool force)
        {
            lock (_gate)
            {
                if (_progress is null) return null;
                var now = DateTimeOffset.UtcNow;
                if (!force && _persistedPercent is { } previous &&
                    Math.Abs(previous - _progress.Percent) < 5 && now - _lastProgressWrite < TimeSpan.FromSeconds(1)) return null;
                _persistedPercent = _progress.Percent;
                _lastProgressWrite = now;
                return _progress;
            }
        }

        public sealed record Progress(int Percent, int? Processed, int? Total, string? Message);
    }
}
