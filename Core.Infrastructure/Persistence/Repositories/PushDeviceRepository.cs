using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class PushDeviceRepository(
    CoreDbContext dbContext,
    ILogger<PushDeviceRepository> logger) : IPushDeviceRepository
{
    public async Task<List<PushDevice>> ListByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.PushDevices
                .AsNoTracking()
                .Where(d => d.UserId == userId)
                .OrderByDescending(d => d.LastSeenAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(PushDeviceRepository), nameof(ListByUserAsync), userId);
            throw;
        }
    }

    public async Task<PushDevice?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.PushDevices.FirstOrDefaultAsync(d => d.Token == token, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(PushDeviceRepository), nameof(GetByTokenAsync));
            throw;
        }
    }

    public async Task<PushDevice?> GetOwnedAsync(Guid userId, Guid deviceId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.PushDevices.FirstOrDefaultAsync(d => d.Id == deviceId && d.UserId == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(PushDeviceRepository), nameof(GetOwnedAsync), userId);
            throw;
        }
    }

    public async Task<int> CountByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.PushDevices.CountAsync(d => d.UserId == userId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(PushDeviceRepository), nameof(CountByUserAsync), userId);
            throw;
        }
    }

    public void Add(PushDevice device) => dbContext.PushDevices.Add(device);

    public void Remove(PushDevice device) => dbContext.PushDevices.Remove(device);

    public async Task<int> DeleteByIdsAsync(IReadOnlyCollection<Guid> deviceIds, CancellationToken cancellationToken = default)
    {
        if (deviceIds.Count == 0)
            return 0;
        try
        {
            return await dbContext.PushDevices
                .Where(d => deviceIds.Contains(d.Id))
                .ExecuteDeleteAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(PushDeviceRepository), nameof(DeleteByIdsAsync));
            throw;
        }
    }

    public async Task<Result> SaveChangesAsRegistrationResultAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_PushDevices_Token"
        })
        {
            logger.LogWarning("Push device token unique index hit — a concurrent request registered the same token");
            return Result.Failure(Error.Conflict("PushDevice.AlreadyRegistered", "This device is already being registered. Try again."));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(PushDeviceRepository), nameof(SaveChangesAsRegistrationResultAsync));
            throw;
        }
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(PushDeviceRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
