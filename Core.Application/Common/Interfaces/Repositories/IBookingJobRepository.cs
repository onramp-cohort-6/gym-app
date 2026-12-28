using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A booking the reminder job may have to announce.</summary>
public sealed record DueReminder(Guid BookingId, Guid MemberUserId, Guid SessionId, DateTimeOffset StartsAt, string ServiceName);

/// <summary>A booking a job has to close, with the start of its session.</summary>
public sealed record DueBooking(Guid BookingId, Guid MemberUserId, Guid SessionId, DateTimeOffset StartsAt);

/// <summary>
/// The reads and claims of the booking jobs (M3.9-B). A job has no session gym: it asks which gyms have work (across all
/// gyms), then selects one with <c>ITenantScope.UseWorkspace</c>; every other call sees that gym only.
/// </summary>
public interface IBookingJobRepository
{
    Task<List<Guid>> ListGymsWithSeriesAsync(DateOnly repeatsUntilAtLeast, CancellationToken cancellationToken = default);

    Task<List<Guid>> ListGymsWithSessionsAsync(
        IReadOnlyCollection<BookingStatus> statuses, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);

    /// <summary>Not tracked: series that are not cancelled and repeat on or after <paramref name="today"/>.</summary>
    Task<List<SessionSeries>> ListLiveSeriesAsync(DateOnly today, CancellationToken cancellationToken = default);

    /// <summary>The start of the series' latest session, or null when it has none.</summary>
    Task<DateTimeOffset?> GetLastStartOfSeriesAsync(Guid seriesId, CancellationToken cancellationToken = default);

    /// <summary>Approved bookings of scheduled sessions starting in (now, until] that miss the reminder for that start.</summary>
    Task<List<DueReminder>> ListDueRemindersAsync(bool oneHour, DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken = default);

    /// <summary>Records the reminder for this start. True for exactly one caller, so a member is told once.</summary>
    Task<bool> TryClaimReminderAsync(Guid bookingId, bool oneHour, DateTimeOffset startsAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bookings in <paramref name="status"/> of sessions that are not cancelled and start in [from, to], oldest start first,
    /// at most <paramref name="take"/> of them.
    /// </summary>
    Task<List<DueBooking>> ListBookingsAsync(
        BookingStatus status, DateTimeOffset from, DateTimeOffset to, int take = int.MaxValue, CancellationToken cancellationToken = default);

    /// <summary>Forgets every unsaved change, so a failed gym's work is not saved with the next gym's.</summary>
    void DiscardChanges();

    /// <summary>The member's accepted check-in on that gym-local day, or null.</summary>
    Task<Guid?> GetAcceptedCheckInAsync(Guid memberUserId, DateOnly localDate, CancellationToken cancellationToken = default);
}
