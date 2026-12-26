using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands.CreateBooking;

/// <summary>A member asks for a place in a session (<c>POST /bookings</c>). Any member of the session gym.</summary>
[RequiresFeature(FeatureRegistry.Keys.GymServices)]
public sealed record CreateBookingCommand(CreateBookingRequest Request) : ICommand<BookingCreatedDto>;
