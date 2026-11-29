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
