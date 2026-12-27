using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Bookings;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class BookingQueryRepository(
    CoreDbContext dbContext,
    ILogger<BookingQueryRepository> logger) : IBookingQueryRepository
{
    public async Task<(List<StaffBookingRow> Items, int TotalCount)> ListAsync(
        StaffBookingFilter filter, DateTimeOffset utcNow, PageRequest page, CancellationToken cancellationToken = default)
    {
        try
        {
            // Bookings, Sessions and Services are gym scoped, so the session gym's tenant filter keeps other gyms out.
            var query = from b in dbContext.Bookings.AsNoTracking()
                        join s in dbContext.Sessions on b.SessionId equals s.Id
                        join sv in dbContext.Services on s.ServiceId equals sv.Id
                        select new { b, s, sv };

            if (filter.Status is { } status)
                query = query.Where(x => x.b.Status == status);
            if (filter.FromUtc is { } from)
                query = query.Where(x => x.s.StartsAt >= from);
            if (filter.ToUtcExclusive is { } to)
                query = query.Where(x => x.s.StartsAt < to);
            if (filter.ServiceId is { } serviceId)
                query = query.Where(x => x.s.ServiceId == serviceId);
            if (filter.SessionId is { } sessionId)
                query = query.Where(x => x.b.SessionId == sessionId);
            if (filter.UserId is { } userId)
                query = query.Where(x => x.b.MemberUserId == userId);
            if (filter.Search is not null)
            {
                var pattern = SearchPattern.Contains(filter.Search);
                query = query.Where(x => dbContext.Users.Any(u => u.Id == x.b.MemberUserId && (
                    (u.FirstName != null && EF.Functions.ILike(u.FirstName, pattern, "\\"))
                    || (u.LastName != null && EF.Functions.ILike(u.LastName, pattern, "\\"))
                    || (u.FirstName != null && u.LastName != null && EF.Functions.ILike(u.FirstName + " " + u.LastName, pattern, "\\"))
                    || (u.Username != null && EF.Functions.ILike(u.Username, pattern, "\\")))));
            }

            var total = await query.CountAsync(cancellationToken);

            // Rank 0: Requested, session not started. Rank 1: Requested, session started. Rank 2: everything else.
            // Ranks 0 and 1 go by request time (oldest first), rank 2 by session start (newest first); the id breaks ties.
            var open = BookingStatus.Requested;
            var items = await query
                .Select(x => new
                {
                    x.b, x.s, x.sv,
                    Rank = x.b.Status == open ? (x.s.StartsAt > utcNow ? 0 : 1) : 2,
                })
                .OrderBy(x => x.Rank)
                .ThenBy(x => x.Rank < 2 ? (DateTimeOffset?)x.b.CreatedAt : null)
                .ThenByDescending(x => x.Rank == 2 ? (DateTimeOffset?)x.s.StartsAt : null)
                .ThenBy(x => x.b.Id)
                .Skip(page.Skip)
                .Take(page.PageSize)
                .Select(x => new StaffBookingRow(
                    x.b.Id, x.b.Status, x.b.MemberUserId,
                    dbContext.Users.Where(u => u.Id == x.b.MemberUserId).Select(u => u.FirstName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.b.MemberUserId).Select(u => u.LastName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.b.MemberUserId).Select(u => u.Username).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.b.MemberUserId).Select(u => u.ProfilePicUrl).FirstOrDefault(),
                    x.sv.Name, x.s.StartsAt,
                    dbContext.Users.Where(u => u.Id == x.s.CoachUserId).Select(u => u.FirstName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.s.CoachUserId).Select(u => u.LastName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.s.CoachUserId).Select(u => u.Username).FirstOrDefault(),
                    x.b.Note,
                    dbContext.Users.Where(u => u.Id == x.b.DecidedByUserId).Select(u => u.FirstName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.b.DecidedByUserId).Select(u => u.LastName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.b.DecidedByUserId).Select(u => u.Username).FirstOrDefault(),
                    x.b.DecidedAt))
                .ToListAsync(cancellationToken);
            return (items, total);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(BookingQueryRepository), nameof(ListAsync));
            throw;
        }
    }
}
