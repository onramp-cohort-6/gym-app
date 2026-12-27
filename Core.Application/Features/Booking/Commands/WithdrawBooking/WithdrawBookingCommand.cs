using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.WithdrawBooking;

/// <summary>A member takes back a request that is still Requested and whose session has not started (<c>POST /bookings/{id}/withdraw</c>). Own booking only.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record WithdrawBookingCommand(Guid Id) : ICommand<BookingStateDto>;
