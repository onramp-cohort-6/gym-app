using Core.Application.Common.GymTime;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking;

public enum CoachScheduleStatus
{
    Ok,
    OutsideCoachHours,
    CoachTimeOff,
}

/// <summary>
/// Can a coach take a session from <c>startsAt</c> to <c>endsAt</c>? The session must lie inside the weekly blocks of its
/// gym-local day (blocks that touch count as one), then clear every time off. Outside the hours wins when both apply.
/// Block times are turned into instants for that date, so daylight-saving days work: a time in the spring-forward gap
/// moves to the first valid instant, a repeated time is its first occurrence.
/// </summary>
public static class CoachScheduleRule
{
    /// <summary><paramref name="weekly"/> and <paramref name="timeOff"/> must be those of one coach.</summary>
    public static CoachScheduleStatus Check(
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        TimeZoneInfo zone,
        IEnumerable<CoachAvailability> weekly,
        IEnumerable<CoachTimeOff> timeOff)
    {
        var date = GymTime.ToLocal(startsAt, zone).Date;

        // How far from the start the coach's hours reach without a break.
        var coveredUntil = startsAt;
        foreach (var block in weekly.Where(b => b.DayOfWeek == date.DayOfWeek).OrderBy(b => b.StartTime))
        {
            var opens = GymTime.ToUtcLenient(date, block.StartTime, zone);
            var closes = GymTime.ToUtcLenient(date, block.EndTime, zone);
            if (opens <= coveredUntil && closes > coveredUntil)
            {
                coveredUntil = closes;
            }
        }

        if (endsAt <= startsAt || coveredUntil < endsAt)
        {
            return CoachScheduleStatus.OutsideCoachHours;
        }

        return timeOff.Any(t => t.StartsAt < endsAt && t.EndsAt > startsAt)
            ? CoachScheduleStatus.CoachTimeOff
            : CoachScheduleStatus.Ok;
    }
}
