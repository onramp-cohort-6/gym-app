using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Jobs;
using Microsoft.EntityFrameworkCore;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class JobRepository(CoreDbContext db) : IJobRepository
{
    private const int MaxJobDefinitions = 100;
    private const int MaxLogsPerRun = 200001;

    public Task<List<JobDefinition>> GetDefinitionsForSchedulingAsync(CancellationToken cancellationToken) =>
        db.JobDefinitions.AsNoTracking()
            .OrderBy(d => d.Key)
            .Take(MaxJobDefinitions)
            .ToListAsync(cancellationToken);

    public Task<int> CountActiveDefinitionsAsync(CancellationToken cancellationToken) =>
        db.JobDefinitions.AsNoTracking().CountAsync(d => d.IsEnabled, cancellationToken);

    public Task<bool> HasActiveRunAsync(Guid definitionId, CancellationToken cancellationToken) =>
        db.JobRuns.AsNoTracking().AnyAsync(r =>
            r.JobDefinitionId == definitionId &&
            (r.Status == JobRunStatus.Scheduled || r.Status == JobRunStatus.Running),
            cancellationToken);

    public Task<JobDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.JobDefinitions.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<JobDefinition?> GetByKeyAsync(string key, CancellationToken cancellationToken) =>
        db.JobDefinitions.AsNoTracking().FirstOrDefaultAsync(d => d.Key == key, cancellationToken);

    public Task<JobDefinition?> GetByKeyForUpdateAsync(string key, CancellationToken cancellationToken) =>
        db.JobDefinitions.FirstOrDefaultAsync(d => d.Key == key, cancellationToken);

    public async Task<List<JobSummary>> GetSummariesAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var definitions = await db.JobDefinitions.AsNoTracking()
            .OrderBy(d => d.Key)
            .Take(MaxJobDefinitions)
            .ToListAsync(cancellationToken);
        var definitionIds = definitions.Select(d => d.Id).ToArray();
        var runs = db.JobRuns.AsNoTracking()
            .Where(r => definitionIds.Contains(r.JobDefinitionId));
        if (from is not null) runs = runs.Where(r => r.ScheduledAt >= from);
        if (to is not null) runs = runs.Where(r => r.ScheduledAt <= to);

        var aggregates = await runs
            .GroupBy(r => r.JobDefinitionId)
            .Select(g => new
            {
                Id = g.Key,
                Total = g.Count(),
                Succeeded = g.Count(r => r.Status == JobRunStatus.Succeeded),
                Failed = g.Count(r => r.Status == JobRunStatus.Failed),
                LastSucceededAt = g.Where(r => r.Status == JobRunStatus.Succeeded).Max(r => r.CompletedAt),
                LastFailedAt = g.Where(r => r.Status == JobRunStatus.Failed).Max(r => r.CompletedAt)
            })
            .ToListAsync(cancellationToken);
        var avgDurations = await runs
            .Where(r => r.StartedAt != null && r.CompletedAt != null)
            .GroupBy(r => r.JobDefinitionId)
            .Select(g => new
            {
                Id = g.Key,
                AverageMs = g.Average(r => (r.CompletedAt!.Value - r.StartedAt!.Value).TotalMilliseconds)
            })
            .ToListAsync(cancellationToken);
        var avgDurationByDefinition = avgDurations.ToDictionary(x => x.Id, x => (long?)Math.Round(x.AverageMs));

        var latestRuns = await runs
            .GroupBy(r => r.JobDefinitionId)
            .Select(g => g.OrderByDescending(r => r.ScheduledAt).ThenByDescending(r => r.Id).First())
            .ToListAsync(cancellationToken);

        var triggerUserIds = latestRuns.Where(r => r.TriggeredBy != null).Select(r => r.TriggeredBy!.Value).Distinct().ToList();
        var triggerNames = await LoadUserNamesAsync(triggerUserIds, cancellationToken);

        return definitions.Select(d =>
        {
            var aggregate = aggregates.FirstOrDefault(a => a.Id == d.Id);
            var latest = latestRuns.FirstOrDefault(r => r.JobDefinitionId == d.Id);
            var latestName = latest?.TriggeredBy is { } latestTriggeredBy && triggerNames.TryGetValue(latestTriggeredBy, out var latestFound)
                ? latestFound
                : null;

            return new JobSummary(
                d,
                latest is null ? null : ToRunListItem(latest, latestName),
                aggregate?.Total ?? 0,
                aggregate?.Succeeded ?? 0,
                aggregate?.Failed ?? 0,
                avgDurationByDefinition.GetValueOrDefault(d.Id),
                aggregate?.LastSucceededAt,
                aggregate?.LastFailedAt);
        }).ToList();
    }

    public async Task<(List<JobRunListItem> Items, int TotalCount)> GetRunsAsync(
        Guid definitionId,
        JobRunStatus? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = db.JobRuns.AsNoTracking().Where(r => r.JobDefinitionId == definitionId);
        if (status is not null) query = query.Where(r => r.Status == status);
        if (from is not null) query = query.Where(r => r.ScheduledAt >= from);
        if (to is not null) query = query.Where(r => r.ScheduledAt <= to);

        var count = await query.CountAsync(cancellationToken);
        var runs = await query.OrderByDescending(r => r.ScheduledAt).ThenByDescending(r => r.Id)
            .Skip(PageRequest.SkipFor(page, pageSize))
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var triggerUserIds = runs.Where(r => r.TriggeredBy != null).Select(r => r.TriggeredBy!.Value).Distinct().ToList();
        var triggerNames = await LoadUserNamesAsync(triggerUserIds, cancellationToken);
        return (runs.Select(r =>
        {
            var name = r.TriggeredBy is { } triggeredBy && triggerNames.TryGetValue(triggeredBy, out var found)
                ? found
                : null;
            return ToRunListItem(r, name);
        }).ToList(), count);
    }

    public async Task<JobRunWithDefinition?> GetRunByIdAsync(Guid runId, CancellationToken cancellationToken)
    {
        var projection = await db.JobRuns.AsNoTracking()
            .Where(r => r.Id == runId)
            .Join(db.JobDefinitions.AsNoTracking(), r => r.JobDefinitionId, d => d.Id, (r, d) => new { Run = r, Definition = d })
            .SingleOrDefaultAsync(cancellationToken);
        if (projection is null) return null;

        var triggerNames = await LoadUserNamesAsync(
            projection.Run.TriggeredBy is null ? [] : [projection.Run.TriggeredBy.Value],
            cancellationToken);

        var runName = projection.Run.TriggeredBy is { } runTriggeredBy && triggerNames.TryGetValue(runTriggeredBy, out var runFound)
            ? runFound
            : null;

        return new JobRunWithDefinition(
            ToRunListItem(projection.Run, runName),
            projection.Definition.Key,
            projection.Definition.Name);
    }

    public async Task<(List<JobRunLog> Items, long LastSequence, bool HasMore, JobRunStatus RunStatus)> GetRunLogsAsync(
        Guid runId,
        long afterSequence,
        int take,
        JobLogLevel? minLevel,
        CancellationToken cancellationToken)
    {
        var runStatus = await db.JobRuns.AsNoTracking()
            .Where(r => r.Id == runId)
            .Select(r => r.Status)
            .SingleAsync(cancellationToken);

        var query = db.JobRunLogs.AsNoTracking()
            .Where(l => l.JobRunId == runId && l.Sequence > afterSequence);
        if (minLevel is not null) query = query.Where(l => l.Level >= minLevel);

        var items = await query.OrderBy(l => l.Sequence).Take(take + 1).ToListAsync(cancellationToken);
        var hasMore = items.Count > take;
        if (hasMore) items.RemoveAt(items.Count - 1);
        var lastSequence = items.Count == 0 ? afterSequence : items[^1].Sequence;

        return (items, lastSequence, hasMore, runStatus);
    }

    public Task<List<JobRunLog>> GetAllRunLogsAsync(Guid runId, JobLogLevel? minLevel, CancellationToken cancellationToken)
    {
        var query = db.JobRunLogs.AsNoTracking().Where(l => l.JobRunId == runId);
        if (minLevel is not null) query = query.Where(l => l.Level >= minLevel);
        return query.OrderBy(l => l.Sequence)
            .Take(MaxLogsPerRun)
            .ToListAsync(cancellationToken);
    }

    public async Task<(int Deleted, IReadOnlyCollection<Guid> RunIds)> DeleteRunLogsOlderThanAsync(Guid definitionId, DateTimeOffset cutoff, int batchSize, CancellationToken cancellationToken)
    {
        var rows = await db.JobRunLogs.AsNoTracking()
            .Where(l => l.JobRun!.JobDefinitionId == definitionId && l.Timestamp < cutoff)
            .OrderBy(l => l.Timestamp)
            .Select(l => new { l.Id, l.JobRunId })
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        if (rows.Count == 0) return (0, []);
        var ids = rows.Select(l => l.Id).ToArray();
        var deleted = await db.JobRunLogs.Where(l => ids.Contains(l.Id)).ExecuteDeleteAsync(cancellationToken);
        return (deleted, rows.Select(l => l.JobRunId).Distinct().ToArray());
    }

    public async Task CreateScheduledRunAsync(JobRun run, CancellationToken cancellationToken)
    {
        db.JobRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        db.SaveChangesAsync(cancellationToken);

    private async Task<Dictionary<Guid, string>> LoadUserNamesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0) return [];
        return await db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                Name = string.IsNullOrWhiteSpace($"{u.FirstName} {u.LastName}".Trim())
                    ? u.Email ?? u.Username ?? "Unknown"
                    : $"{u.FirstName} {u.LastName}".Trim()
            })
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
    }

    private static JobRunListItem ToRunListItem(JobRun run, string? triggeredByName)
    {
        var durationMs = run.StartedAt is not null && run.CompletedAt is not null
            ? (long?)Math.Max(0, (run.CompletedAt.Value - run.StartedAt.Value).TotalMilliseconds)
            : null;

        return new JobRunListItem(
            run.Id,
            run.Status,
            run.ScheduledAt,
            run.StartedAt,
            run.CompletedAt,
            run.TriggeredBy,
            triggeredByName,
            run.Error,
            run.ProgressPercent,
            run.ProcessedItems,
            run.TotalItems,
            run.ProgressMessage,
            durationMs,
            run.LogCount);
    }
}
