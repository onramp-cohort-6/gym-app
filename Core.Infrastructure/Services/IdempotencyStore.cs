using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Options;
using Core.Domain.Idempotency;
using Core.Infrastructure.Persistence;

namespace Core.Infrastructure.Services;

/// <summary>
/// PostgreSQL store: the claim is an insert guarded by a unique index, so the loser of a race reads the winner's row.
/// Not Redis: here it is an optional fail-open cache, while exactly-once needs a durable atomic claim.
/// </summary>
public sealed class IdempotencyStore(CoreDbContext db, IOptions<IdempotencyOptions> options) : IIdempotencyStore
{
    public async Task<IdempotencyClaim> TryBeginAsync(
        Guid userId, Guid workspaceId, string route, Guid key, string requestHash, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        // Up to three attempts: an expired or just-released row is cleared, then the insert is tried again.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var now = DateTimeOffset.UtcNow;
            var record = new IdempotencyRecord
            {
                Id = Guid.NewGuid(), UserId = userId, WorkspaceId = workspaceId, Route = route, Key = key,
                RequestHash = requestHash, State = IdempotencyState.InProgress, StartedAt = now,
                ExpiresAt = now.AddHours(Math.Max(1, settings.TtlHours)),
                LockedUntil = now.AddSeconds(Math.Max(5, settings.LockSeconds)),
                LeaseId = Guid.NewGuid(),
            };

            try
            {
                db.IdempotencyRecords.Add(record);
                await db.SaveChangesAsync(cancellationToken);
                return new IdempotencyClaim(IdempotencyOutcome.Started, record.Id, LeaseId: record.LeaseId);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                db.Entry(record).State = EntityState.Detached;
            }

            var existing = await db.IdempotencyRecords.AsNoTracking()
                .FirstOrDefaultAsync(r => r.UserId == userId && r.WorkspaceId == workspaceId && r.Route == route && r.Key == key, cancellationToken);
            if (existing is null)
            {
                continue; // deleted meanwhile (released or purged): try to claim again
            }

            if (existing.ExpiresAt <= now)
            {
                await db.IdempotencyRecords.Where(r => r.Id == existing.Id && r.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
                continue;
            }

            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                return new IdempotencyClaim(IdempotencyOutcome.KeyReused, existing.Id);
            }

            if (existing.State == IdempotencyState.Completed)
            {
                return new IdempotencyClaim(
                    IdempotencyOutcome.Replay, existing.Id, existing.ResponseStatus ?? 200, existing.ResponseContentType, existing.ResponseBody ?? []);
            }

            // In progress. A crashed first request must not hold the key forever: take over once its lease ran out.
            var lease = now.AddSeconds(Math.Max(5, settings.LockSeconds));
            var leaseId = Guid.NewGuid();
            var taken = await db.IdempotencyRecords
                .Where(r => r.Id == existing.Id && r.State == IdempotencyState.InProgress && r.LockedUntil <= now)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.LockedUntil, lease)
                    .SetProperty(r => r.LeaseId, leaseId), cancellationToken);
            return taken == 1
                ? new IdempotencyClaim(IdempotencyOutcome.Started, existing.Id, LeaseId: leaseId)
                : new IdempotencyClaim(IdempotencyOutcome.InProgress, existing.Id);
        }

        // Lost the race three times in a row: the key is busy.
        return new IdempotencyClaim(IdempotencyOutcome.InProgress, Guid.Empty);
    }

    public async Task CompleteAsync(
        Guid recordId, Guid leaseId, int status, string? contentType, byte[] body, CancellationToken cancellationToken = default) =>
        await db.IdempotencyRecords
            .Where(r => r.Id == recordId && r.LeaseId == leaseId && r.State == IdempotencyState.InProgress)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.State, IdempotencyState.Completed)
                .SetProperty(r => r.ResponseStatus, status)
                .SetProperty(r => r.ResponseContentType, contentType)
                .SetProperty(r => r.ResponseBody, body), cancellationToken);

    public async Task HoldAsync(Guid recordId, Guid leaseId, CancellationToken cancellationToken = default) =>
        await db.IdempotencyRecords
            .Where(r => r.Id == recordId && r.LeaseId == leaseId && r.State == IdempotencyState.InProgress)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.LockedUntil, r => r.ExpiresAt), cancellationToken);

    public async Task ReleaseAsync(Guid recordId, Guid leaseId, CancellationToken cancellationToken = default) =>
        await db.IdempotencyRecords
            .Where(r => r.Id == recordId && r.LeaseId == leaseId && r.State == IdempotencyState.InProgress)
            .ExecuteDeleteAsync(cancellationToken);

}
