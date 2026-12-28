using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class BookingJobRepository(CoreDbContext dbContext, ITenantScope tenantScope) : IBookingJobRepository
{
    private const string Reason = "booking jobs: which gyms have work, read before any gym is selected";

    public async Task<List<Guid>> ListGymsWithSeriesAsync(DateOnly repeatsUntilAtLeast, CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass(Reason);
        return await dbContext.SessionSeries
            .Where(s => s.CancelledAt == null && s.RepeatUntil >= repeatsUntilAtLeast)
            .Select(s => s.WorkspaceId).Distinct().ToListAsync(cancellationToken);
    }

    public async Task<List<Guid>> ListGymsWithSessionsAsync(
        IReadOnlyCollection<BookingStatus> statuses, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default)
    {
        using var bypass = tenantScope.Bypass(Reason);
        return await (
                from booking in dbContext.Bookings
                join session in dbContext.Sessions on booking.SessionId equals session.Id
                where statuses.Contains(booking.Status) && session.StartsAt >= @from && session.StartsAt <= to
                select booking.WorkspaceId)
            .Distinct().ToListAsync(cancellationToken);
    }

    public Task<List<SessionSeries>> ListLiveSeriesAsync(DateOnly today, CancellationToken cancellationToken = default)
        => dbContext.SessionSeries.AsNoTracking()
            .Where(s => s.CancelledAt == null && s.RepeatUntil >= today)
            .OrderBy(s => s.Id).ToListAsync(cancellationToken);

    public async Task<DateTimeOffset?> GetLastStartOfSeriesAsync(Guid seriesId, CancellationToken cancellationToken = default)
        => await dbContext.Sessions.Where(s => s.SeriesId == seriesId)
            .Select(s => (DateTimeOffset?)s.StartsAt).MaxAsync(cancellationToken);

    public Task<List<DueReminder>> ListDueRemindersAsync(bool oneHour, DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken = default)
        => (from booking in dbContext.Bookings
            join session in dbContext.Sessions on booking.SessionId equals session.Id
            join service in dbContext.Services on session.ServiceId equals service.Id
            where booking.Status == BookingStatus.Approved && session.Status == SessionStatus.Scheduled
                  && session.StartsAt > now && session.StartsAt <= until
                  && (oneHour
                      ? booking.Reminder1hFor == null || booking.Reminder1hFor != session.StartsAt
                      : booking.Reminder24hFor == null || booking.Reminder24hFor != session.StartsAt)
            orderby session.StartsAt, booking.Id
            select new DueReminder(booking.Id, booking.MemberUserId, session.Id, session.StartsAt, service.Name))
            .ToListAsync(cancellationToken);

    public async Task<bool> TryClaimReminderAsync(Guid bookingId, bool oneHour, DateTimeOffset startsAt, CancellationToken cancellationToken = default)
    {
        var due = dbContext.Bookings.Where(b => b.Id == bookingId && b.Status == BookingStatus.Approved);
        var claimed = oneHour
            ? await due.Where(b => b.Reminder1hFor == null || b.Reminder1hFor != startsAt)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Reminder1hFor, startsAt), cancellationToken)
            : await due.Where(b => b.Reminder24hFor == null || b.Reminder24hFor != startsAt)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Reminder24hFor, startsAt), cancellationToken);
        return claimed == 1;
    }

    public void DiscardChanges() => dbContext.ChangeTracker.Clear();

    public Task<List<DueBooking>> ListBookingsAsync(
        BookingStatus status, DateTimeOffset from, DateTimeOffset to, int take = int.MaxValue, CancellationToken cancellationToken = default)
        => (from booking in dbContext.Bookings
            join session in dbContext.Sessions on booking.SessionId equals session.Id
            where booking.Status == status && session.Status != SessionStatus.Cancelled
                  && session.StartsAt >= @from && session.StartsAt <= to
            orderby session.StartsAt, booking.Id
            select new DueBooking(booking.Id, booking.MemberUserId, session.Id, session.StartsAt))
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<Guid?> GetAcceptedCheckInAsync(Guid memberUserId, DateOnly localDate, CancellationToken cancellationToken = default)
        => await dbContext.CheckIns
            .Where(c => c.UserId == memberUserId && c.LocalDate == localDate && c.Status == CheckInStatus.Accepted)
            .Select(c => (Guid?)c.Id).FirstOrDefaultAsync(cancellationToken);
}
