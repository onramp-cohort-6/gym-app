using Microsoft.EntityFrameworkCore;
using Npgsql;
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

    public async Task<bool> TryReserveAttemptAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default)
    {
        var reserved = await dbContext.PhoneVerificationCodes
            .Where(x => x.Id == codeId && x.ConsumedAt == null && x.FailedAttempts < maxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.FailedAttempts, x => x.FailedAttempts + 1), cancellationToken);
        if (reserved == 0)
            return false;
        return true;
    }

    public async Task<bool> TryConsumeAsync(Guid codeId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var spent = await dbContext.PhoneVerificationCodes
            .Where(x => x.Id == codeId && x.ConsumedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ConsumedAt, (DateTimeOffset?)now), cancellationToken);
        return spent == 1;
    }

    public async Task BurnIfExhaustedAsync(Guid codeId, int maxAttempts, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        await dbContext.PhoneVerificationCodes
            .Where(x => x.Id == codeId && x.ConsumedAt == null && x.FailedAttempts >= maxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ConsumedAt, (DateTimeOffset?)now), cancellationToken);
    }

    public Task<bool> IsConfirmedElsewhereAsync(string e164, Guid exceptPhoneNumberId, CancellationToken cancellationToken = default) =>
        dbContext.PhoneNumbers
            .AsNoTracking()
            .AnyAsync(p => p.IsVerified && p.NormalizedNumber == e164 && p.Id != exceptPhoneNumberId, cancellationToken);

    public async Task<bool> TrySaveConfirmationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_PhoneNumbers_NormalizedNumber"
        })
        {
            return false;
        }
    }

    public void Add(PhoneVerificationCode code) => dbContext.PhoneVerificationCodes.Add(code);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
