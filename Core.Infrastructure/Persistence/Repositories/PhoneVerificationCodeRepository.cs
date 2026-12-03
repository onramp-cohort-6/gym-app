using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class PhoneVerificationCodeRepository(CoreDbContext dbContext) : IPhoneVerificationCodeRepository
{
    public Task<PhoneVerificationCode?> GetLatestForPhoneAsync(Guid phoneNumberId, CancellationToken cancellationToken = default) =>
        dbContext.PhoneVerificationCodes
            .Where(x => x.PhoneNumberId == phoneNumberId)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountSinceAsync(Guid userId, DateTimeOffset since, CancellationToken cancellationToken = default) =>
        dbContext.PhoneVerificationCodes
            .AsNoTracking()
            .CountAsync(x => x.UserId == userId && x.CreatedAt >= since, cancellationToken);

    public async Task ConsumeOpenForPhoneAsync(Guid phoneNumberId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var open = await dbContext.PhoneVerificationCodes
            .Where(x => x.PhoneNumberId == phoneNumberId && x.ConsumedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var row in open)
            row.ConsumedAt = now;
    }

    public void Add(PhoneVerificationCode code) => dbContext.PhoneVerificationCodes.Add(code);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
