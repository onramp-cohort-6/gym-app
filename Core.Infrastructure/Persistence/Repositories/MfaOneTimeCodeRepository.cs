using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class MfaOneTimeCodeRepository(CoreDbContext dbContext, ILogger<MfaOneTimeCodeRepository> logger) : IMfaOneTimeCodeRepository
{
    public async Task<MfaOneTimeCode?> GetValidByHashAsync(Guid userId, MfaChannel channel, string codeHash, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.MfaOneTimeCodes
                .Where(x =>
                    x.UserId == userId &&
                    x.Channel == channel &&
                    x.CodeHash == codeHash &&
                    x.UsedAt == null &&
                    x.ExpiresAt > DateTimeOffset.UtcNow)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, Channel={Channel}", nameof(MfaOneTimeCodeRepository), nameof(GetValidByHashAsync), userId, channel);
            throw;
        }
    }

    public async Task<bool> TryConsumeAsync(Guid codeId, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            var spent = await dbContext.MfaOneTimeCodes
                .Where(x => x.Id == codeId && x.UsedAt == null && x.ExpiresAt > now)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedAt, (DateTimeOffset?)now), cancellationToken);
            return spent == 1;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. CodeId={CodeId}", nameof(MfaOneTimeCodeRepository), nameof(TryConsumeAsync), codeId);
            throw;
        }
    }

    public async Task<(DateTimeOffset? Latest, int CountSince)> GetSendStatsAsync(
        Guid userId, MfaChannel channel, DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        try
        {
            var rows = dbContext.MfaOneTimeCodes.AsNoTracking().Where(x => x.UserId == userId && x.Channel == channel);
            var latest = await rows.MaxAsync(x => (DateTimeOffset?)x.CreatedAt, cancellationToken);
            var count = await rows.CountAsync(x => x.CreatedAt >= since, cancellationToken);
            return (latest, count);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(MfaOneTimeCodeRepository), nameof(GetSendStatsAsync), userId);
            throw;
        }
    }

    public void Add(MfaOneTimeCode code)
    {
        try
        {
            dbContext.MfaOneTimeCodes.Add(code);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. MfaOneTimeCodeId={MfaOneTimeCodeId}", nameof(MfaOneTimeCodeRepository), nameof(Add), code.Id);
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
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(MfaOneTimeCodeRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
