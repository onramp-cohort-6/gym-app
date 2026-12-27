using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.CancelBooking;

/// <summary>
/// A member cancels an Approved booking whose session has not started (<c>POST /bookings/{id}/cancel</c>). More than
/// <c>BookingCancelWindowHours</c> before the start it is Cancelled at once and the place is free; inside the window it becomes
/// CancelRequested for staff to decide. Own booking only.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record CancelBookingCommand(Guid Id) : ICommand<BookingStateDto>;
