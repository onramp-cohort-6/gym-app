using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ConsumedMfaChallengeRepository(CoreDbContext dbContext) : IConsumedMfaChallengeRepository
{
    public async Task<bool> TryConsumeAsync(Guid jti, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
    {
        var row = new ConsumedMfaChallenge { Id = jti, ExpiresAt = expiresAt, ConsumedAt = DateTimeOffset.UtcNow };
        dbContext.ConsumedMfaChallenges.Add(row);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Someone redeemed this challenge first. Forget the failed insert so nothing retries it on a later save.
            dbContext.Entry(row).State = EntityState.Detached;
            return false;
        }
    }
}
