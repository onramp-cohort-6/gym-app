using Core.Application.Common.Paging;
using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One booking of the staff list with the names the screen shows.</summary>
public sealed record StaffBookingRow(
    Guid Id,
    BookingStatus Status,
    Guid MemberUserId,
    string? MemberFirstName,
    string? MemberLastName,
    string? MemberUsername,
    string? MemberAvatarUrl,
    string ServiceName,
    DateTimeOffset StartsAt,
    string? CoachFirstName,
    string? CoachLastName,
    string? CoachUsername,
    string? Note,
    string? DeciderFirstName,
    string? DeciderLastName,
    string? DeciderUsername,
    DateTimeOffset? DecidedAt);

/// <summary>Filters of the staff bookings list; the dates are already UTC bounds of the gym-local days.</summary>
public sealed record StaffBookingFilter(
    BookingStatus? Status, DateTimeOffset? FromUtc, DateTimeOffset? ToUtcExclusive,
    Guid? ServiceId, Guid? SessionId, Guid? UserId, string? Search);

/// <summary>Read-only projection of bookings for staff. Every read is subject to the tenancy filter.</summary>
public interface IBookingQueryRepository
{
    /// <summary>
    /// One offset page in a total, stable order, so paging never repeats or skips a row:
    /// first Requested bookings whose session has not started (oldest request first), then Requested bookings whose session
    /// already started (oldest request first; staff can only reject them), then every other booking (newest session first).
    /// The booking id breaks ties.
    /// </summary>
    Task<(List<StaffBookingRow> Items, int TotalCount)> ListAsync(
        StaffBookingFilter filter, DateTimeOffset utcNow, PageRequest page, CancellationToken cancellationToken = default);
}
