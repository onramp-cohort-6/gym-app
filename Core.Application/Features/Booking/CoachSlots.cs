using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking;

internal static class CoachSlots
{
    /// <summary>Monday first (the gym week), then by start time.</summary>
    public static List<AvailabilitySlotDto> Ordered(IEnumerable<AvailabilitySlotDto> slots) =>
        slots.OrderBy(s => ((int)s.DayOfWeek + 6) % 7).ThenBy(s => s.StartTime).ToList();
}
