using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class MfaResetRequestRepository(CoreDbContext dbContext) : IMfaResetRequestRepository
{
    public Task<MfaResetRequest?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        dbContext.MfaResetRequests.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CancelTokenHash == tokenHash, cancellationToken);

    public Task<MfaResetRequest?> GetOpenForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.MfaResetRequests.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId
                && (x.Status == MfaResetRequestStatus.Pending || x.Status == MfaResetRequestStatus.Processing), cancellationToken);

    public Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default) =>
        dbContext.MfaResetRequests.AsNoTracking()
            .CountAsync(x => x.UserId == userId && x.CreatedAt >= since, cancellationToken);

    public async Task<bool> TryAddAsync(MfaResetRequest request, CancellationToken cancellationToken = default)
    {
        dbContext.MfaResetRequests.Add(request);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_MfaResetRequests_UserId_Open"
        })
        {
            // A concurrent request for the same user won; this one is dropped, not an error.
            dbContext.Entry(request).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> TryCancelAsync(Guid requestId, DateTimeOffset now, string reason, CancellationToken cancellationToken = default) =>
        await dbContext.MfaResetRequests
            .Where(x => x.Id == requestId && x.Status == MfaResetRequestStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, MfaResetRequestStatus.Cancelled)
                .SetProperty(x => x.ResolvedAt, (DateTimeOffset?)now)
                .SetProperty(x => x.ResolvedReason, reason)
                .SetProperty(x => x.UpdatedAt, (DateTimeOffset?)now), cancellationToken) > 0;

    public Task<List<Guid>> GetDueIdsAsync(DateTimeOffset now, int take, CancellationToken cancellationToken = default) =>
        dbContext.MfaResetRequests.AsNoTracking()
            .Where(x => x.CompletesAt <= now
                && (x.Status == MfaResetRequestStatus.Pending
                    || (x.Status == MfaResetRequestStatus.Processing && (x.LockedUntil == null || x.LockedUntil < now))))
            .OrderBy(x => x.CompletesAt)
            .Select(x => x.Id)
            .Take(Math.Max(1, take))
            .ToListAsync(cancellationToken);

    public async Task<bool> TryClaimAsync(Guid requestId, DateTimeOffset now, DateTimeOffset leaseUntil, CancellationToken cancellationToken = default) =>
        await dbContext.MfaResetRequests
            .Where(x => x.Id == requestId && x.CompletesAt <= now
                && (x.Status == MfaResetRequestStatus.Pending
                    || (x.Status == MfaResetRequestStatus.Processing && (x.LockedUntil == null || x.LockedUntil < now))))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, MfaResetRequestStatus.Processing)
                .SetProperty(x => x.LockedUntil, (DateTimeOffset?)leaseUntil)
                .SetProperty(x => x.UpdatedAt, (DateTimeOffset?)now), cancellationToken) > 0;

    public Task<MfaResetRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default) =>
        dbContext.MfaResetRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == requestId, cancellationToken);

    public async Task<bool> TryResolveAsync(
        Guid requestId, MfaResetRequestStatus status, DateTimeOffset now, string reason, CancellationToken cancellationToken = default) =>
        await dbContext.MfaResetRequests
            .Where(x => x.Id == requestId && x.Status == MfaResetRequestStatus.Processing)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.LockedUntil, (DateTimeOffset?)null)
                .SetProperty(x => x.ResolvedAt, (DateTimeOffset?)now)
                .SetProperty(x => x.ResolvedReason, reason)
                .SetProperty(x => x.UpdatedAt, (DateTimeOffset?)now), cancellationToken) > 0;

    public Task<int> PurgeResolvedBeforeAsync(DateTimeOffset before, CancellationToken cancellationToken = default) =>
        dbContext.MfaResetRequests
            .Where(x => (x.Status == MfaResetRequestStatus.Completed || x.Status == MfaResetRequestStatus.Cancelled)
                && x.ResolvedAt != null && x.ResolvedAt < before)
            .ExecuteDeleteAsync(cancellationToken);
}
