namespace Core.Domain.Bookings;

/// <summary>Rules about what a booking status means for the places of a session. One definition, used everywhere.</summary>
public static class BookingStatusRules
{
    /// <summary>
    /// The statuses that HOLD a place in a session: Approved, CancelRequested (the place stays taken while staff decide)
    /// and Attended (check-in may mark it before the class starts, and the place must not look free). A Requested booking
    /// takes no place. Booking, approving, lowering the capacity, the service list and the staff list all count with this.
    /// </summary>
    public static readonly BookingStatus[] HoldsPlace = [BookingStatus.Approved, BookingStatus.CancelRequested, BookingStatus.Attended];

    /// <summary>Does a booking with this status hold a place? For in-memory checks; queries use <see cref="HoldsPlace"/>.</summary>
    public static bool HoldsAPlace(BookingStatus status) => HoldsPlace.Contains(status);
}
