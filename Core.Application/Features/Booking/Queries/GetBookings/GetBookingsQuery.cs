using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetBookings;

/// <summary>
/// The gym's bookings for staff (<c>GET /bookings</c>, <c>bookings.manage</c>): offset page; <c>From</c> and <c>To</c> are
/// gym-local dates (inclusive) on the session start.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetBookingsQuery(
    int Page, int PageSize, BookingStatus? Status, DateOnly? From, DateOnly? To,
    Guid? ServiceId, Guid? SessionId, Guid? UserId, string? Search) : IQuery<PagedResponse<StaffBookingDto>>;
