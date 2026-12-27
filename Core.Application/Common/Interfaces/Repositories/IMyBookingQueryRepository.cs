using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One of the caller's bookings with the names the screen shows.</summary>
public sealed record MyBookingRow(
    Guid Id,
    BookingStatus Status,
    string ServiceName,
    ServiceKind Kind,
    string? CoachFirstName,
    string? CoachLastName,
    string? CoachUsername,
    string? SpaceName,
    DateTimeOffset StartsAt,
    SessionStatus SessionStatus,
    string? Note);

/// <summary>Which tab of "my bookings" a query reads.</summary>
public enum MyBookingTab
{
    Upcoming,
    Pending,
    History,
}

/// <summary>Position after the last row of the previous page: the session start and the booking id.</summary>
public sealed record MyBookingCursor(DateTimeOffset StartsAt, Guid Id);

/// <summary>Read-only projection of the caller's own bookings. Every read is subject to the tenancy filter.</summary>
public interface IMyBookingQueryRepository
{
    /// <summary>
    /// Up to <paramref name="limit"/> bookings of <paramref name="userId"/> for one tab, in one query. Upcoming: Approved, session
    /// Scheduled and not started. Pending: Requested or CancelRequested, session Scheduled and not started. History: every other
    /// booking. Upcoming and Pending are soonest first, History newest first; the booking id breaks ties.
    /// </summary>
    Task<List<MyBookingRow>> ListAsync(
        Guid userId, MyBookingTab tab, DateTimeOffset utcNow, MyBookingCursor? after, int limit, CancellationToken cancellationToken = default);
}
