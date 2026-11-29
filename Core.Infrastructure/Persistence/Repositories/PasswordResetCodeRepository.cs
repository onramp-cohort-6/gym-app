using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class PasswordResetCodeRepository(CoreDbContext dbContext) : IPasswordResetCodeRepository
{
    public Task<PasswordResetCode?> GetLatestForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.PasswordResetCodes
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default) =>
        dbContext.PasswordResetCodes
            .AsNoTracking()
            .CountAsync(x => x.UserId == userId && x.CreatedAt >= since, cancellationToken);

    public async Task ConsumeOpenForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var open = await dbContext.PasswordResetCodes
            .Where(x => x.UserId == userId && x.ConsumedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var row in open)
            row.ConsumedAt = now;
    }

    public void Add(PasswordResetCode code) => dbContext.PasswordResetCodes.Add(code);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
