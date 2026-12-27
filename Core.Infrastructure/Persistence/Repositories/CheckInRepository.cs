using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.CheckIns;
using DomainCheckIn = Core.Domain.CheckIns.CheckIn;

namespace Core.Infrastructure.Persistence.Repositories;

/// <summary>Subject to the tenancy filter: only check-ins of the session gym are visible.</summary>
public sealed class CheckInRepository(CoreDbContext dbContext) : ICheckInRepository
{
    public Task<bool> AcceptedExistsAsync(Guid userId, DateOnly localDate, CancellationToken cancellationToken = default) =>
        dbContext.CheckIns.AnyAsync(c => c.UserId == userId && c.LocalDate == localDate && c.Status == CheckInStatus.Accepted, cancellationToken);

    public Task<int> CountAcceptedAsync(Guid userId, DateOnly fromLocalDate, DateOnly toLocalDate, CancellationToken cancellationToken = default) =>
        dbContext.CheckIns.CountAsync(
            c => c.UserId == userId && c.Status == CheckInStatus.Accepted && c.LocalDate >= fromLocalDate && c.LocalDate <= toLocalDate,
            cancellationToken);

    public async Task AddRefusedAsync(DomainCheckIn refused, CancellationToken cancellationToken = default)
    {
        dbContext.CheckIns.Add(refused);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TryAddAcceptedAsync(DomainCheckIn accepted, CancellationToken cancellationToken = default)
    {
        dbContext.CheckIns.Add(accepted);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(accepted).State = EntityState.Detached;
            return false;
        }
    }
}
