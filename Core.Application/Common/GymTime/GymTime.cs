namespace Core.Application.Common.GymTime;

/// <summary>A gym-local calendar date and wall-clock time, the two halves of an instant seen in the gym's time zone.</summary>
public readonly record struct GymLocalDateTime(DateOnly Date, TimeOnly Time);

/// <summary>
/// Conversions between UTC instants and the gym's wall clock. Instants are always stored and sent in UTC; opening hours,
/// session start times and every daily rule (one check-in a day, streaks, Comeback) are gym-local, from
/// <c>Workspace.TimeZone</c> (an IANA id such as <c>Asia/Beirut</c>). The functions are pure: they take the zone and,
/// where "now" matters, the current UTC instant, so jobs and tests control both.
/// <para>
/// Daylight saving: a local time inside the spring-forward gap does not exist. <see cref="ToUtc"/> refuses it (422, for
/// user input); <see cref="ToUtcLenient"/> moves it to the first valid instant (for jobs, which must never fail). A
/// local time inside the fall-back hour happens twice; both functions take the first occurrence (the earlier instant).
/// </para>
/// The week starts on Monday, gym-local.
/// </summary>
public static class GymTime
{
    /// <summary>Resolves an IANA time zone id. Null or blank is <c>Gym.TimeZoneRequired</c>, an unknown id <c>Gym.TimeZoneInvalid</c> (both 422).</summary>
    public static Result<TimeZoneInfo> ResolveZone(string? ianaId)
    {
        if (string.IsNullOrWhiteSpace(ianaId))
        {
            return Result<TimeZoneInfo>.Failure(Error.Validation("Gym.TimeZoneRequired", "Set the gym time zone first."));
        }

        try
        {
            return Result<TimeZoneInfo>.Success(TimeZoneInfo.FindSystemTimeZoneById(ianaId.Trim()));
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return Result<TimeZoneInfo>.Failure(Error.Validation("Gym.TimeZoneInvalid", "The gym time zone is not a known IANA time zone."));
        }
    }

    /// <summary>
    /// The UTC instant of a gym-local date and time. A time that does not exist (spring-forward gap) is 422
    /// <c>Gym.LocalTimeDoesNotExist</c>; an ambiguous time (fall-back hour) is the first occurrence.
    /// </summary>
    public static Result<DateTimeOffset> ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = Local(date, time);
        if (zone.IsInvalidTime(local))
        {
            return Result<DateTimeOffset>.Failure(Error.Validation(
                "Gym.LocalTimeDoesNotExist", "That time does not exist in the gym's time zone on that day (clocks move forward)."));
        }

        return Result<DateTimeOffset>.Success(Resolve(local, zone));
    }

    /// <summary>
    /// Like <see cref="ToUtc"/> but never fails: a time that does not exist moves forward to the first valid instant
    /// after the gap (00:30 on a night when 00:00 jumps to 01:00 becomes 01:00). For background jobs (weekly series,
    /// reminders). Documented, so a series keeps its slot instead of being skipped.
    /// </summary>
    public static DateTimeOffset ToUtcLenient(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = Local(date, time);
        if (zone.IsInvalidTime(local))
        {
            // Gaps are an hour or two and end on a whole minute: walk forward from the minute to the first valid one.
            local = new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0, DateTimeKind.Unspecified);
            do
            {
                local = local.AddMinutes(1);
            }
            while (zone.IsInvalidTime(local));
        }

        return Resolve(local, zone);
    }

    /// <summary>The gym-local date and time of a UTC instant.</summary>
    public static GymLocalDateTime ToLocal(DateTimeOffset instant, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(instant, zone);
        return new GymLocalDateTime(DateOnly.FromDateTime(local.DateTime), TimeOnly.FromDateTime(local.DateTime));
    }

    /// <summary>The gym-local date at <paramref name="utcNow"/>: the "today" of every daily rule.</summary>
    public static DateOnly Today(DateTimeOffset utcNow, TimeZoneInfo zone) => ToLocal(utcNow, zone).Date;

    /// <summary>The Monday of the week that contains <paramref name="date"/> (a Monday is its own week start).</summary>
    public static DateOnly StartOfWeek(DateOnly date)
    {
        var sinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-sinceMonday);
    }

    /// <summary>Monday to Sunday (both inclusive) of the week that contains <paramref name="date"/>.</summary>
    public static (DateOnly Start, DateOnly End) WeekRange(DateOnly date)
    {
        var start = StartOfWeek(date);
        return (start, AddDaysClamped(start, 6) ?? DateOnly.MaxValue);
    }

    /// <summary>
    /// The UTC bounds of one gym-local day, start inclusive and end exclusive (the next local midnight). The span is
    /// 23 or 25 hours on a daylight-saving day, so "check-ins today" never uses a fixed 24 hours.
    /// </summary>
    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtc) LocalDayRangeUtc(DateOnly date, TimeZoneInfo zone) =>
        (ToUtcLenient(date, TimeOnly.MinValue, zone), EndBoundUtc(AddDaysClamped(date, 1), zone));

    /// <summary>The UTC bounds of the gym-local week that contains <paramref name="date"/>: Monday 00:00 up to, not including, the next Monday.</summary>
    public static (DateTimeOffset StartUtc, DateTimeOffset EndUtc) LocalWeekRangeUtc(DateOnly date, TimeZoneInfo zone)
    {
        var start = StartOfWeek(date);
        return (ToUtcLenient(start, TimeOnly.MinValue, zone), EndBoundUtc(AddDaysClamped(start, 7), zone));
    }

    // Null when the result would be past the last date.
    private static DateOnly? AddDaysClamped(DateOnly date, int days) =>
        date.DayNumber <= DateOnly.MaxValue.DayNumber - days ? date.AddDays(days) : null;

    // An exclusive end bound: local midnight of the date, or the end of the range when there is no such date.
    private static DateTimeOffset EndBoundUtc(DateOnly? date, TimeZoneInfo zone) =>
        date is { } end ? ToUtcLenient(end, TimeOnly.MinValue, zone) : DateTimeOffset.MaxValue;

    private static DateTime Local(DateOnly date, TimeOnly time) =>
        DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);

    // A valid local time. In the fall-back hour take the larger offset: that is the first, earlier instant.
    private static DateTimeOffset Resolve(DateTime local, TimeZoneInfo zone)
    {
        var offset = zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Max()
            : zone.GetUtcOffset(local);
        // The first and last dates can leave the DateTimeOffset range once the offset is applied.
        var utcTicks = Math.Clamp(local.Ticks - offset.Ticks, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks);
        return new DateTimeOffset(utcTicks, TimeSpan.Zero);
    }
}
