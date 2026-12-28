using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class MyBookingQueryRepository(
    CoreDbContext dbContext,
    ILogger<MyBookingQueryRepository> logger) : IMyBookingQueryRepository
{
    public async Task<List<MyBookingRow>> ListAsync(
        Guid userId, MyBookingTab tab, DateTimeOffset utcNow, MyBookingCursor? after, int limit, CancellationToken cancellationToken = default)
    {
        try
        {
            // Bookings, Sessions and Services are gym scoped: the session gym's tenant filter keeps other gyms out.
            var query = from b in dbContext.Bookings.AsNoTracking()
                        join s in dbContext.Sessions on b.SessionId equals s.Id
                        join sv in dbContext.Services on s.ServiceId equals sv.Id
                        where b.MemberUserId == userId
                        select new { b, s, sv };

            var requested = BookingStatus.Requested;
            var approved = BookingStatus.Approved;
            var cancelRequested = BookingStatus.CancelRequested;
            var attended = BookingStatus.Attended; // a check-in marks it early; it stays upcoming until the session ends
            var scheduled = SessionStatus.Scheduled;
            query = tab switch
            {
                MyBookingTab.Upcoming => query.Where(x => (x.b.Status == approved || x.b.Status == attended) && x.s.EndsAt > utcNow && x.s.Status == scheduled),
                MyBookingTab.Pending => query.Where(x => (x.b.Status == requested || x.b.Status == cancelRequested)
                    && x.s.StartsAt > utcNow && x.s.Status == scheduled),
                _ => query.Where(x => !(x.s.Status == scheduled
                    && (((x.b.Status == approved || x.b.Status == attended) && x.s.EndsAt > utcNow)
                        || ((x.b.Status == requested || x.b.Status == cancelRequested) && x.s.StartsAt > utcNow)))),
            };

            if (tab == MyBookingTab.History)
            {
                if (after is { } h)
                    query = query.Where(x => x.s.StartsAt < h.StartsAt || (x.s.StartsAt == h.StartsAt && x.b.Id.CompareTo(h.Id) < 0));
                query = query.OrderByDescending(x => x.s.StartsAt).ThenByDescending(x => x.b.Id);
            }
            else
            {
                if (after is { } a)
                    query = query.Where(x => x.s.StartsAt > a.StartsAt || (x.s.StartsAt == a.StartsAt && x.b.Id.CompareTo(a.Id) > 0));
                query = query.OrderBy(x => x.s.StartsAt).ThenBy(x => x.b.Id);
            }

            return await query
                .Take(limit)
                .Select(x => new MyBookingRow(
                    x.b.Id, x.b.Status, x.sv.Name, x.sv.Kind,
                    dbContext.Users.Where(u => u.Id == x.s.CoachUserId).Select(u => u.FirstName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.s.CoachUserId).Select(u => u.LastName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == x.s.CoachUserId).Select(u => u.Username).FirstOrDefault(),
                    dbContext.Spaces.Where(p => p.Id == x.s.SpaceId).Select(p => p.Name).FirstOrDefault(),
                    x.s.StartsAt, x.s.Status, x.b.Note))
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{Repository}.{Method} failed", nameof(MyBookingQueryRepository), nameof(ListAsync));
            throw;
        }
    }
}
