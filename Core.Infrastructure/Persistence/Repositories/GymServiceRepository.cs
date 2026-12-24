using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class GymServiceRepository(CoreDbContext dbContext) : IGymServiceRepository
{
    public async Task<IReadOnlyList<Service>> ListAsync(ServiceListFilter filter, CancellationToken cancellationToken = default)
        => await ListQuery(filter).ToListAsync(cancellationToken);

    public Task<Service?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Services.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<UpcomingSessionRow>> ListUpcomingSessionsAsync(
        IReadOnlyCollection<Guid> serviceIds, DateTimeOffset now, CancellationToken cancellationToken = default)
        => serviceIds.Count == 0 ? [] : await UpcomingSessionsQuery(serviceIds, now).ToListAsync(cancellationToken);

    public void Add(Service service) => dbContext.Services.Add(service);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);

    /// <summary>Public so a test can check the SQL translation without a database.</summary>
    public IQueryable<Service> ListQuery(ServiceListFilter filter)
    {
        var services = dbContext.Services.AsNoTracking();

        if (!filter.IncludeInactive)
            services = services.Where(s => s.IsActive);
        if (filter.Kind is { } kind)
            services = services.Where(s => s.Kind == kind);
        if (filter.SessionFrom is { } from && filter.SessionTo is { } to)
        {
            services = services.Where(s => dbContext.Sessions.Any(x =>
                x.ServiceId == s.Id && x.Status == SessionStatus.Scheduled && x.StartsAt >= from && x.StartsAt < to));
        }

        if (filter.After is { } after)
        {
            services = services.Where(s => s.CreatedAt < after.CreatedAt
                || (s.CreatedAt == after.CreatedAt && s.Id.CompareTo(after.Id) < 0));
        }

        return services.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).Take(filter.Take);
    }

    /// <summary>Public so a test can check the SQL translation without a database.</summary>
    public IQueryable<UpcomingSessionRow> UpcomingSessionsQuery(IReadOnlyCollection<Guid> serviceIds, DateTimeOffset now) =>
        from session in dbContext.Sessions.AsNoTracking()
        where serviceIds.Contains(session.ServiceId) && session.Status == SessionStatus.Scheduled && session.StartsAt > now
        // A deleted account is no longer shown as a coach.
        join user in dbContext.Users.Where(u => !u.IsDeleted) on session.CoachUserId equals (Guid?)user.Id into coaches
        from coach in coaches.DefaultIfEmpty()
        join room in dbContext.Spaces on session.SpaceId equals (Guid?)room.Id into rooms
        from space in rooms.DefaultIfEmpty()
        orderby session.StartsAt, session.Id
        select new UpcomingSessionRow(
            session.Id,
            session.ServiceId,
            session.StartsAt,
            session.Capacity,
            // A place is taken once approved; it stays taken while a cancellation waits for staff.
            dbContext.Bookings.Count(b => b.SessionId == session.Id
                && (b.Status == BookingStatus.Approved || b.Status == BookingStatus.CancelRequested)),
            coach == null ? null : coach.Id,
            coach.FirstName,
            coach.LastName,
            coach.Username,
            coach.ProfilePicUrl,
            space.Name);
}
