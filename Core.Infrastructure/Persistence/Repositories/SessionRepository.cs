using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class SessionRepository(CoreDbContext dbContext) : ISessionRepository
{
    private static readonly BookingStatus[] OpenStatuses = [BookingStatus.Requested, BookingStatus.Approved, BookingStatus.CancelRequested];

    public async Task<Result<T>> RunExclusiveAsync<T>(
        Guid workspaceId, Guid? coachUserId, Guid? spaceId, IReadOnlyCollection<Guid> sessionIds, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // Session rows first (sorted), so every write that changes the places of a session runs in turn.
            if (sessionIds.Count > 0)
            {
                var ids = sessionIds.Distinct().Order().ToArray();
                await dbContext.Database.ExecuteSqlAsync(
                    $"SELECT \"Id\" FROM \"Sessions\" WHERE \"Id\" = ANY({ids}) ORDER BY \"Id\" FOR UPDATE", cancellationToken);
            }

            // Then the coach and the space. Locks are taken in one fixed order so two requests that share a coach and a space cannot wait on each other.
            var keys = new List<string>();
            if (coachUserId is { } coach)
                keys.Add($"session-coach:{workspaceId}:{coach}");
            if (spaceId is { } space)
                keys.Add($"session-space:{workspaceId}:{space}");
            foreach (var key in keys.Order(StringComparer.Ordinal))
            {
                await dbContext.Database.ExecuteSqlAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);
            }

            var result = await work();
            if (result.IsSuccess)
                await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }

    public Task LockSeriesAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Database.ExecuteSqlAsync($"SELECT \"Id\" FROM \"SessionSeries\" WHERE \"Id\" = {id} FOR UPDATE", cancellationToken);

    // This must stay a fresh database read: callers lock the session first and then rely on seeing the current row.
    public async Task<Session?> GetSessionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // A copy this context already holds (an earlier try of the same request) would be returned with its old values, so a cancel
        // or a coach change that landed meanwhile would be missed. Dropping an unchanged copy makes this read hit the database.
        foreach (var entry in dbContext.ChangeTracker.Entries<Session>().Where(e => e.Entity.Id == id && e.State == EntityState.Unchanged).ToList())
            entry.State = EntityState.Detached;
        return await dbContext.Sessions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public Task<Session?> PeekSessionAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Sessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<List<Guid>> ListFutureSessionIdsOfSeriesAsync(Guid seriesId, DateTimeOffset now, CancellationToken cancellationToken = default)
        => dbContext.Sessions.AsNoTracking()
            .Where(s => s.SeriesId == seriesId && s.Status == SessionStatus.Scheduled && s.StartsAt > now)
            .Select(s => s.Id).ToListAsync(cancellationToken);

    public Task<SessionSeries?> GetSeriesAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.SessionSeries.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<Space?> GetSpaceAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Spaces.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> CoachIsBusyAsync(
        Guid coachUserId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default)
        => dbContext.Sessions.AsNoTracking().AnyAsync(s =>
            s.CoachUserId == coachUserId && s.Status == SessionStatus.Scheduled && s.Id != exceptSessionId
            && s.StartsAt < endsAt && s.EndsAt > startsAt, cancellationToken);

    public Task<int> CountInSpaceAsync(
        Guid spaceId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default)
        => dbContext.Sessions.AsNoTracking().CountAsync(s =>
            s.SpaceId == spaceId && s.Status == SessionStatus.Scheduled && s.Id != exceptSessionId
            && s.StartsAt < endsAt && s.EndsAt > startsAt, cancellationToken);

    public Task<List<Booking>> ListOpenBookingsAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        return dbContext.Bookings
            .Where(b => sessionIds.Contains(b.SessionId) && (OpenStatuses.Contains(b.Status)
                || (b.Status == BookingStatus.Attended && dbContext.Sessions.Any(s => s.Id == b.SessionId && s.StartsAt > now))))
            .ToListAsync(cancellationToken);
    }

    public Task<List<Guid>> ListAttendanceSessionIdsAsync(Guid memberUserId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default)
        => AttendanceBookings(memberUserId)
            .Join(dbContext.Sessions.Where(s => s.Status != SessionStatus.Cancelled && s.StartsAt >= from && s.StartsAt < to),
                b => b.SessionId, s => s.Id, (b, s) => s.Id)
            .Distinct().ToListAsync(cancellationToken);

    public Task<List<Booking>> ListAttendanceBookingsAsync(Guid memberUserId, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default)
        => AttendanceBookings(memberUserId)
            .Where(b => sessionIds.Contains(b.SessionId) && dbContext.Sessions.Any(s => s.Id == b.SessionId && s.Status != SessionStatus.Cancelled))
            .ToListAsync(cancellationToken);

    private IQueryable<Booking> AttendanceBookings(Guid memberUserId)
        => dbContext.Bookings.Where(b => b.MemberUserId == memberUserId
            && (b.Status == BookingStatus.Approved || (b.Status == BookingStatus.NoShow && b.DecidedByUserId == null)));

    public Task<List<Session>> ListFutureOfSeriesAsync(Guid seriesId, DateTimeOffset now, CancellationToken cancellationToken = default)
        => dbContext.Sessions.Where(s => s.SeriesId == seriesId && s.Status == SessionStatus.Scheduled && s.StartsAt > now)
            .ToListAsync(cancellationToken);

    public async Task<List<StaffSessionRow>> ListStaffAsync(
        DateTimeOffset from, DateTimeOffset to, Guid? serviceId, Guid? coachUserId, Guid? spaceId, SessionStatus? status,
        CancellationToken cancellationToken = default)
    {
        var sessions = dbContext.Sessions.AsNoTracking().Where(s => s.StartsAt >= from && s.StartsAt < to);
        if (serviceId is not null)
            sessions = sessions.Where(s => s.ServiceId == serviceId);
        if (coachUserId is not null)
            sessions = sessions.Where(s => s.CoachUserId == coachUserId);
        if (spaceId is not null)
            sessions = sessions.Where(s => s.SpaceId == spaceId);
        if (status is not null)
            sessions = sessions.Where(s => s.Status == status);

        var booked = BookingStatusRules.HoldsPlace;
        return await sessions.OrderBy(s => s.StartsAt).ThenBy(s => s.Id)
            .Select(s => new StaffSessionRow(
                s,
                dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.FirstName).FirstOrDefault(),
                dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.LastName).FirstOrDefault(),
                dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.Username).FirstOrDefault(),
                dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.ProfilePicUrl).FirstOrDefault(),
                dbContext.Spaces.Where(p => p.Id == s.SpaceId).Select(p => p.Name).FirstOrDefault(),
                dbContext.Bookings.Count(b => b.SessionId == s.Id && booked.Contains(b.Status))))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<MemberSessionRow>> ListForMemberAsync(
        Guid serviceId, DateTimeOffset from, DateTimeOffset to, Guid? coachUserId, Guid memberUserId, CancellationToken cancellationToken = default)
    {
        var sessions = dbContext.Sessions.AsNoTracking().Where(s => s.ServiceId == serviceId && s.StartsAt >= from && s.StartsAt < to);
        if (coachUserId is not null)
            sessions = sessions.Where(s => s.CoachUserId == coachUserId);

        var booked = BookingStatusRules.HoldsPlace;
        var mine = dbContext.Bookings.Where(b => b.MemberUserId == memberUserId
            && (b.Status == BookingStatus.Requested || booked.Contains(b.Status)));
        return await sessions.OrderBy(s => s.StartsAt).ThenBy(s => s.Id)
            .Select(s => new MemberSessionRow(
                new StaffSessionRow(
                    s,
                    dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.FirstName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.LastName).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.Username).FirstOrDefault(),
                    dbContext.Users.Where(u => u.Id == s.CoachUserId).Select(u => u.ProfilePicUrl).FirstOrDefault(),
                    dbContext.Spaces.Where(p => p.Id == s.SpaceId).Select(p => p.Name).FirstOrDefault(),
                    dbContext.Bookings.Count(b => b.SessionId == s.Id && booked.Contains(b.Status))),
                mine.Where(b => b.SessionId == s.Id).OrderByDescending(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefault(),
                mine.Where(b => b.SessionId == s.Id).OrderByDescending(b => b.CreatedAt).Select(b => (BookingStatus?)b.Status).FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasOpenBookingAsync(Guid sessionId, Guid memberUserId, CancellationToken cancellationToken = default)
        => dbContext.Bookings.AsNoTracking().AnyAsync(b =>
            b.SessionId == sessionId && b.MemberUserId == memberUserId
            && (b.Status == BookingStatus.Requested || BookingStatusRules.HoldsPlace.Contains(b.Status)),
            cancellationToken);

    public Task<int> CountTakenAsync(Guid sessionId, CancellationToken cancellationToken = default)
        => dbContext.Bookings.AsNoTracking().CountAsync(b => b.SessionId == sessionId && BookingStatusRules.HoldsPlace.Contains(b.Status), cancellationToken);

    public Task<List<Guid>> ListFutureOpenBookingSessionIdsOfMemberAsync(Guid memberUserId, DateTimeOffset now, CancellationToken cancellationToken = default)
        => dbContext.Bookings.AsNoTracking()
            .Where(b => b.MemberUserId == memberUserId && (OpenStatuses.Contains(b.Status) || b.Status == BookingStatus.Attended))
            .Join(dbContext.Sessions.Where(s => s.Status == SessionStatus.Scheduled && s.StartsAt > now), b => b.SessionId, s => s.Id, (b, s) => s.Id)
            .Distinct().ToListAsync(cancellationToken);

    public Task<List<Booking>> ListFutureOpenBookingsOfMemberAsync(Guid memberUserId, DateTimeOffset now, CancellationToken cancellationToken = default)
        => dbContext.Bookings
            .Where(b => b.MemberUserId == memberUserId && (OpenStatuses.Contains(b.Status) || b.Status == BookingStatus.Attended)
                && dbContext.Sessions.Any(s => s.Id == b.SessionId && s.Status == SessionStatus.Scheduled && s.StartsAt > now))
            .ToListAsync(cancellationToken);

    public Task<bool> HasFutureSessionsAsCoachAsync(Guid coachUserId, DateTimeOffset now, CancellationToken cancellationToken = default)
        => dbContext.Sessions.AsNoTracking().AnyAsync(s => s.CoachUserId == coachUserId && s.Status == SessionStatus.Scheduled && s.StartsAt > now, cancellationToken);

    public Task<Booking?> PeekBookingAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<Booking?> GetBookingAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public void Add(Booking booking) => dbContext.Bookings.Add(booking);

    public void Add(Session session) => dbContext.Sessions.Add(session);

    public void Add(SessionSeries series) => dbContext.SessionSeries.Add(series);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
