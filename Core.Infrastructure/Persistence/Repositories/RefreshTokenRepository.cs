using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository(CoreDbContext dbContext, ILogger<RefreshTokenRepository> logger) : IRefreshTokenRepository
{
    public async Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.RefreshTokens
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(RefreshTokenRepository), nameof(GetByTokenHashAsync));
            throw;
        }
    }


    public async Task<bool> TryRevokeAsync(Guid tokenId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
    {
        try
        {
            var rows = await dbContext.RefreshTokens
                .Where(x => x.Id == tokenId && x.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, revokedAt), cancellationToken);
            return rows == 1;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. TokenId={TokenId}", nameof(RefreshTokenRepository), nameof(TryRevokeAsync), tokenId);
            throw;
        }
    }

    public async Task RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
    {
        try
        {
            var tokens = await dbContext.RefreshTokens
                .Where(x => x.UserId == userId && x.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in tokens)
            {
                token.RevokedAt = revokedAt;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(RefreshTokenRepository), nameof(RevokeAllForUserAsync), userId);
            throw;
        }
    }

    public async Task<List<RefreshToken>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.RefreshTokens
                .Where(x => x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > DateTimeOffset.UtcNow)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}", nameof(RefreshTokenRepository), nameof(GetActiveByUserIdAsync), userId);
            throw;
        }
    }

    public async Task<RefreshToken?> GetActiveBySessionIdAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.RefreshTokens
                .FirstOrDefaultAsync(x =>
                    x.UserId == userId &&
                    x.SessionId == sessionId &&
                    x.RevokedAt == null &&
                    x.ExpiresAt > DateTimeOffset.UtcNow,
                    cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, SessionId={SessionId}", nameof(RefreshTokenRepository), nameof(GetActiveBySessionIdAsync), userId, sessionId);
            throw;
        }
    }

    public async Task RevokeAllForUserExceptSessionAsync(Guid userId, Guid exceptSessionId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
    {
        try
        {
            var tokens = await dbContext.RefreshTokens
                .Where(x => x.UserId == userId && x.RevokedAt == null && x.SessionId != exceptSessionId)
                .ToListAsync(cancellationToken);

            foreach (var token in tokens)
            {
                token.RevokedAt = revokedAt;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. UserId={UserId}, ExceptSessionId={ExceptSessionId}", nameof(RefreshTokenRepository), nameof(RevokeAllForUserExceptSessionAsync), userId, exceptSessionId);
            throw;
        }
    }

    public async Task<int> RevokeAllActiveAsync(DateTimeOffset revokedAt, string? revokedBy, CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.RefreshTokens
                .Where(x => x.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.RevokedAt, revokedAt)
                    .SetProperty(x => x.UpdatedAt, revokedAt)
                    .SetProperty(x => x.UpdatedBy, revokedBy),
                    cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(RefreshTokenRepository), nameof(RevokeAllActiveAsync));
            throw;
        }
    }

    public void Add(RefreshToken refreshToken)
    {
        try
        {
            dbContext.RefreshTokens.Add(refreshToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed. RefreshTokenId={RefreshTokenId}", nameof(RefreshTokenRepository), nameof(Add), refreshToken.Id);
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
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(RefreshTokenRepository), nameof(SaveChangesAsync));
            throw;
        }
    }
}
