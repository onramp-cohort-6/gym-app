using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class RecoveryCodeRepository(CoreDbContext dbContext, ILogger<RecoveryCodeRepository> logger) : IRecoveryCodeRepository
{
    public async Task<RecoveryCode?> GetUnusedByHashAsync(Guid userId, string codeHash, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.RecoveryCodes
                .FirstOrDefaultAsync(x => x.UserId == userId && x.CodeHash == codeHash && x.UsedAt == null, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(RecoveryCodeRepository), nameof(GetUnusedByHashAsync), userId);
            throw;
        }
    }

    public async Task<bool> TryConsumeAsync(Guid codeId, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            var spent = await dbContext.RecoveryCodes
                .Where(x => x.Id == codeId && x.UsedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedAt, (DateTimeOffset?)now), cancellationToken);
            return spent == 1;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. CodeId={CodeId}", nameof(RecoveryCodeRepository), nameof(TryConsumeAsync), codeId);
            throw;
        }
    }

    public async Task<bool> HasAnyUnusedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.RecoveryCodes.AnyAsync(x => x.UserId == userId && x.UsedAt == null, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(RecoveryCodeRepository), nameof(HasAnyUnusedAsync), userId);
            throw;
        }
    }

    public async Task<int> CountUnusedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.RecoveryCodes.CountAsync(x => x.UserId == userId && x.UsedAt == null, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(RecoveryCodeRepository), nameof(CountUnusedAsync), userId);
            throw;
        }
    }

    public async Task RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var codes = await dbContext.RecoveryCodes
                .Where(x => x.UserId == userId)
                .ToListAsync(cancellationToken);

            dbContext.RecoveryCodes.RemoveRange(codes);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(RecoveryCodeRepository), nameof(RemoveAllForUserAsync), userId);
            throw;
        }
    }

    public void AddRange(IEnumerable<RecoveryCode> codes)
    {
        try
        {
            dbContext.RecoveryCodes.AddRange(codes);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(RecoveryCodeRepository), nameof(AddRange));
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
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(RecoveryCodeRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
