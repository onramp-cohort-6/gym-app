using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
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

    public async Task<(List<StaffCheckInRecord> Items, int TotalCount)> ListForStaffAsync(
        DateOnly from, DateOnly to, Guid? userId, CheckInStatus? status, CheckInMethod? method, PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CheckIns.AsNoTracking().Where(c => c.LocalDate >= from && c.LocalDate <= to);
        if (userId is { } id)
            query = query.Where(c => c.UserId == id);
        if (status is { } s)
            query = query.Where(c => c.Status == s);
        if (method is { } m)
            query = query.Where(c => c.Method == m);

        var total = await query.CountAsync(cancellationToken);
        var items = await (
            from c in query
            join u in dbContext.Users on c.UserId equals u.Id
            join k in dbContext.Users on c.CorrectedByUserId equals k.Id into correctors
            from k in correctors.DefaultIfEmpty()
            orderby c.CheckedInAt descending, c.Id descending
            select new StaffCheckInRecord(
                c.Id, c.UserId, u.FirstName, u.LastName, u.Username, c.CheckedInAt, c.LocalDate, c.Status, c.RefusalReason, c.Method,
                c.DistanceMeters, k.FirstName, k.LastName, k.Username, c.CorrectionReason))
            .Skip(page.Skip).Take(page.PageSize).ToListAsync(cancellationToken);
        return (items, total);
    }
}
