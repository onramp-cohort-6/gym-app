namespace Core.Domain.Bookings;

/// <summary>
/// The moves staff may make with <c>PUT /bookings/{id}/status</c>. One table, used by the handler; the contract and the client
/// page list the same moves. Anything not listed is an illegal move (409 <c>Booking.InvalidStatusMove</c>).
/// </summary>
public static class BookingMoveRules
{
    /// <summary>Can a booking go from <paramref name="from"/> to <paramref name="to"/> now? <paramref name="sessionStarted"/> is true once the session start time has passed.</summary>
    public static bool IsAllowed(BookingStatus from, BookingStatus to, bool sessionStarted) => (from, to) switch
    {
        (BookingStatus.Requested, BookingStatus.Approved) => true,
        (BookingStatus.Requested, BookingStatus.Rejected) => true,
        // Before the start staff cancel; after the start the place is marked NoShow instead.
        (BookingStatus.Approved, BookingStatus.Cancelled) => !sessionStarted,
        (BookingStatus.Approved, BookingStatus.Attended) => sessionStarted,
        (BookingStatus.Approved, BookingStatus.NoShow) => sessionStarted,
        // The member asked to cancel: staff accept, or keep the booking (it holds its place all along).
        (BookingStatus.CancelRequested, BookingStatus.Cancelled) => true,
        (BookingStatus.CancelRequested, BookingStatus.Approved) => true,
        // Corrections.
        (BookingStatus.Attended, BookingStatus.NoShow) => sessionStarted,
        (BookingStatus.NoShow, BookingStatus.Attended) => sessionStarted,
        _ => false,
    };

    /// <summary>Does the move take a place that the booking does not hold now? Then the session needs a free place first.</summary>
    public static bool NeedsFreePlace(BookingStatus from, BookingStatus to) =>
        !BookingStatusRules.HoldsAPlace(from) && BookingStatusRules.HoldsAPlace(to);
}
