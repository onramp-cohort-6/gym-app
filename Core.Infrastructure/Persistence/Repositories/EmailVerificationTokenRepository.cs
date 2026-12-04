using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class EmailVerificationTokenRepository(CoreDbContext dbContext, ILogger<EmailVerificationTokenRepository> logger) : IEmailVerificationTokenRepository
{
    public async Task<EmailVerificationToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.EmailVerificationTokens
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(EmailVerificationTokenRepository), nameof(GetByTokenHashAsync));
            throw;
        }
    }

    public async Task<int> CountCodesSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.EmailVerificationTokens
                .AsNoTracking()
                .CountAsync(x => x.UserId == userId && x.IsCode && x.CreatedAt >= since, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(EmailVerificationTokenRepository), nameof(CountCodesSinceAsync), userId);
            throw;
        }
    }

    public async Task<EmailVerificationToken?> GetLatestCodeForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.EmailVerificationTokens
                .Where(x => x.UserId == userId && x.IsCode)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(EmailVerificationTokenRepository), nameof(GetLatestCodeForUserAsync), userId);
            throw;
        }
    }

    public async Task ConsumeOpenForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTimeOffset.UtcNow;
            var open = await dbContext.EmailVerificationTokens
                .Where(x => x.UserId == userId && x.ConsumedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var row in open)
                row.ConsumedAt = now;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(EmailVerificationTokenRepository), nameof(ConsumeOpenForUserAsync), userId);
            throw;
        }
    }

    public async Task<bool> TryReserveAttemptAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default)
    {
        try
        {
            var reserved = await dbContext.EmailVerificationTokens
                .Where(x => x.Id == codeId && x.ConsumedAt == null && x.FailedAttempts < maxAttempts)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.FailedAttempts, x => x.FailedAttempts + 1), cancellationToken);
            if (reserved == 0)
                return false;
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. CodeId={CodeId}", nameof(EmailVerificationTokenRepository), nameof(TryReserveAttemptAsync), codeId);
            throw;
        }
    }

    public async Task<bool> TryConsumeAsync(Guid codeId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var spent = await dbContext.EmailVerificationTokens
            .Where(x => x.Id == codeId && x.ConsumedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ConsumedAt, (DateTimeOffset?)now), cancellationToken);
        return spent == 1;
    }

    public async Task BurnIfExhaustedAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await dbContext.EmailVerificationTokens
            .Where(x => x.Id == codeId && x.ConsumedAt == null && x.FailedAttempts >= maxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ConsumedAt, (DateTimeOffset?)now), cancellationToken);
    }

    public void Add(EmailVerificationToken token)
    {
        try
        {
            dbContext.EmailVerificationTokens.Add(token);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. TokenId={TokenId}", nameof(EmailVerificationTokenRepository), nameof(Add), token.Id);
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
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(EmailVerificationTokenRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
