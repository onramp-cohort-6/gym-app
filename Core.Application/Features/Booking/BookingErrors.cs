using Core.Application.Common;

namespace Core.Application.Features.Booking;

/// <summary>Errors shared by the member booking commands.</summary>
internal static class BookingErrors
{
    public static Error NotFound => Error.NotFound("Booking.NotFound", "Booking not found.");

    public static Error NotAllowed => Error.Forbidden("Booking.NotAllowed", "Only a member can change a booking.");
}
