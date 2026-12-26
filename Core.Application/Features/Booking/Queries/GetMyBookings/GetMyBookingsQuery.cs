using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Queries.GetMyBookings;

/// <summary>The caller's own bookings in the session gym for one tab (<c>GET /me/bookings</c>), cursor paged.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record GetMyBookingsQuery(MyBookingView View = MyBookingView.Upcoming, string? Cursor = null, int? Take = null)
    : IQuery<CursorPage<MyBookingDto>>;
