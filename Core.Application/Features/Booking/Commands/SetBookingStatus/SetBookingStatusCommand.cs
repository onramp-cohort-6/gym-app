using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.SetBookingStatus;

/// <summary>Staff move a booking to a new status (<c>PUT /bookings/{id}/status</c>, <c>bookings.manage</c>).</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record SetBookingStatusCommand(Guid Id, SetBookingStatusRequest Request) : ICommand<BookingDecisionDto>;
