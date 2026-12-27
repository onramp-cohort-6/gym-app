using Core.Api.Common.Serialization;
using Core.Application.Common.GymTime;
using Xunit;

namespace Core.Test;

/// <summary>
/// Pure unit tests (no Docker) for the gym-local time helpers: UTC to and from the gym's wall clock, the gym-local
/// "today", the Monday week start, daylight-saving edges and the shared text formats. Asia/Beirut is the reference
/// zone: UTC+2 in winter, UTC+3 in summer; in 2026 clocks go 00:00 to 01:00 on 29 March and 00:00 back to 23:00 (the
/// evening before) on 25 October.
/// </summary>
public sealed class GymTimeTests
{
    private static readonly TimeZoneInfo Beirut = GymTime.ResolveZone("Asia/Beirut").Value!;

    private static DateTimeOffset Utc(int y, int mo, int d, int h, int mi = 0) => new(y, mo, d, h, mi, 0, TimeSpan.Zero);

    /// <summary>18:00 in Beirut in winter is stored as 16:00 UTC and reads back as 18:00 (the ticket's acceptance case).</summary>
    [Fact]
    public void Winter_evening_round_trips_through_utc()
    {
        var utc = GymTime.ToUtc(new DateOnly(2026, 1, 15), new TimeOnly(18, 0), Beirut);

        Assert.True(utc.IsSuccess);
        Assert.Equal(Utc(2026, 1, 15, 16), utc.Value);
        Assert.Equal(TimeSpan.Zero, utc.Value.Offset);
        Assert.Equal(new GymLocalDateTime(new DateOnly(2026, 1, 15), new TimeOnly(18, 0)), GymTime.ToLocal(utc.Value, Beirut));
    }

    /// <summary>In summer the same wall-clock 18:00 is 15:00 UTC (UTC+3).</summary>
    [Fact]
    public void Summer_evening_round_trips_through_utc()
    {
        var utc = GymTime.ToUtc(new DateOnly(2026, 7, 15), new TimeOnly(18, 0), Beirut);

        Assert.Equal(Utc(2026, 7, 15, 15), utc.Value);
        Assert.Equal(new TimeOnly(18, 0), GymTime.ToLocal(utc.Value, Beirut).Time);
    }

    /// <summary>An instant late in the UTC evening is already the next gym-local day, so "today" follows the gym, not UTC.</summary>
    [Fact]
    public void Today_is_the_gym_local_date_across_midnight()
    {
        var instant = Utc(2026, 1, 15, 23, 30);

        Assert.Equal(new DateOnly(2026, 1, 16), GymTime.Today(instant, Beirut));
        Assert.Equal(new GymLocalDateTime(new DateOnly(2026, 1, 16), new TimeOnly(1, 30)), GymTime.ToLocal(instant, Beirut));
    }

    /// <summary>A time inside the spring-forward gap does not exist: the strict conversion answers 422 Gym.LocalTimeDoesNotExist.</summary>
    [Fact]
    public void Strict_conversion_refuses_a_time_in_the_spring_forward_gap()
    {
        var result = GymTime.ToUtc(new DateOnly(2026, 3, 29), new TimeOnly(0, 30), Beirut);

        Assert.True(result.IsFailure);
        Assert.Equal("Gym.LocalTimeDoesNotExist", result.Error.Code);
        Assert.Equal(Core.Application.Common.ErrorType.Validation, result.Error.Type);
    }

    /// <summary>The lenient conversion moves a gap time forward to the first valid instant (01:00 local = 22:00 UTC the evening before) and never fails.</summary>
    [Fact]
    public void Lenient_conversion_moves_a_gap_time_to_the_first_valid_instant()
    {
        var shifted = GymTime.ToUtcLenient(new DateOnly(2026, 3, 29), new TimeOnly(0, 30), Beirut);

        Assert.Equal(Utc(2026, 3, 28, 22), shifted);
        Assert.Equal(new TimeOnly(1, 0), GymTime.ToLocal(shifted, Beirut).Time);
    }

    /// <summary>For a time that exists, lenient and strict agree.</summary>
    [Fact]
    public void Lenient_conversion_equals_strict_for_an_ordinary_time()
    {
        var date = new DateOnly(2026, 7, 15);
        var time = new TimeOnly(9, 15);

        Assert.Equal(GymTime.ToUtc(date, time, Beirut).Value, GymTime.ToUtcLenient(date, time, Beirut));
    }

    /// <summary>A time in the fall-back hour happens twice; both conversions take the first (summer-time, earlier) instant.</summary>
    [Fact]
    public void Ambiguous_time_resolves_to_the_first_occurrence()
    {
        var date = new DateOnly(2026, 10, 24);
        var time = new TimeOnly(23, 30);

        var strict = GymTime.ToUtc(date, time, Beirut);

        Assert.True(strict.IsSuccess);
        Assert.Equal(Utc(2026, 10, 24, 20, 30), strict.Value); // UTC+3, the first pass of 23:30
        Assert.Equal(strict.Value, GymTime.ToUtcLenient(date, time, Beirut));
    }

    /// <summary>The week starts on Monday: every weekday of a week maps to the same Monday, and a Sunday belongs to the week that ends on it.</summary>
    [Theory]
    [InlineData(2026, 12, 21, 2026, 12, 21)] // Monday
    [InlineData(2026, 12, 23, 2026, 12, 21)] // Wednesday
    [InlineData(2026, 12, 27, 2026, 12, 21)] // Sunday
    [InlineData(2026, 12, 28, 2026, 12, 28)] // next Monday
    [InlineData(2027, 1, 1, 2026, 12, 28)]   // across the year boundary
    [InlineData(2026, 3, 1, 2026, 2, 23)]    // Sunday across a month boundary
    public void Week_starts_on_monday(int y, int m, int d, int ey, int em, int ed)
    {
        Assert.Equal(new DateOnly(ey, em, ed), GymTime.StartOfWeek(new DateOnly(y, m, d)));
    }

    /// <summary>A week range is Monday to Sunday inclusive.</summary>
    [Fact]
    public void Week_range_runs_monday_to_sunday()
    {
        var (start, end) = GymTime.WeekRange(new DateOnly(2026, 12, 24));

        Assert.Equal(new DateOnly(2026, 12, 21), start);
        Assert.Equal(new DateOnly(2026, 12, 27), end);
    }

    /// <summary>An ordinary local day is 24 hours, from local midnight (22:00 UTC the evening before in winter).</summary>
    [Fact]
    public void Local_day_range_is_24_hours_on_an_ordinary_day()
    {
        var (start, end) = GymTime.LocalDayRangeUtc(new DateOnly(2026, 1, 15), Beirut);

        Assert.Equal(Utc(2026, 1, 14, 22), start);
        Assert.Equal(TimeSpan.FromHours(24), end - start);
    }

    /// <summary>The spring-forward day is 23 hours and the fall-back day 25: day ranges never assume 24 hours.</summary>
    [Fact]
    public void Local_day_range_is_23_and_25_hours_on_daylight_saving_days()
    {
        // 00:00 does not exist on the spring-forward day: the day starts at its first valid instant (01:00).
        var spring = GymTime.LocalDayRangeUtc(new DateOnly(2026, 3, 29), Beirut);
        var fall = GymTime.LocalDayRangeUtc(new DateOnly(2026, 10, 24), Beirut);

        Assert.Equal(TimeSpan.FromHours(23), spring.EndUtc - spring.StartUtc);
        Assert.Equal(TimeSpan.FromHours(25), fall.EndUtc - fall.StartUtc);
    }

    /// <summary>The gym-local week range starts at Monday 00:00 local and ends at the next Monday 00:00 local.</summary>
    [Fact]
    public void Local_week_range_spans_monday_to_the_next_monday()
    {
        var (start, end) = GymTime.LocalWeekRangeUtc(new DateOnly(2026, 12, 24), Beirut);

        Assert.Equal(Utc(2026, 12, 20, 22), start);
        Assert.Equal(Utc(2026, 12, 27, 22), end);
    }

    /// <summary>The first possible day and week clamp to the DateTimeOffset range in a zone ahead of UTC, and do not throw.</summary>
    [Theory]
    [InlineData("Asia/Beirut")]
    [InlineData("UTC")]
    [InlineData("America/New_York")]
    public void First_possible_date_stays_inside_the_range(string id)
    {
        var zone = GymTime.ResolveZone(id).Value!;

        var day = GymTime.LocalDayRangeUtc(DateOnly.MinValue, zone);
        var week = GymTime.LocalWeekRangeUtc(DateOnly.MinValue, zone);

        // Only a zone behind UTC has a local midnight after the first instant.
        Assert.Equal(id == "America/New_York", day.StartUtc > DateTimeOffset.MinValue);
        Assert.Equal(day.StartUtc, week.StartUtc);
        Assert.True(day.EndUtc > day.StartUtc);
        Assert.True(week.EndUtc > day.EndUtc);
    }

    /// <summary>The last possible day and week end at DateTimeOffset.MaxValue, and do not throw.</summary>
    [Theory]
    [InlineData("Asia/Beirut")]
    [InlineData("UTC")]
    [InlineData("America/New_York")]
    public void Last_possible_date_ends_at_the_end_of_the_range(string id)
    {
        var zone = GymTime.ResolveZone(id).Value!;

        var day = GymTime.LocalDayRangeUtc(DateOnly.MaxValue, zone);
        var week = GymTime.LocalWeekRangeUtc(DateOnly.MaxValue, zone);

        Assert.Equal(DateTimeOffset.MaxValue, day.EndUtc);
        Assert.Equal(DateTimeOffset.MaxValue, week.EndUtc);
        Assert.True(day.StartUtc < day.EndUtc);
        Assert.True(week.StartUtc < day.StartUtc);
        Assert.Equal((new DateOnly(9999, 12, 27), DateOnly.MaxValue), GymTime.WeekRange(DateOnly.MaxValue));
    }

    /// <summary>A late time on the last date in a zone behind UTC clamps to DateTimeOffset.MaxValue in both conversions.</summary>
    [Fact]
    public void Late_time_on_the_last_date_behind_utc_clamps()
    {
        var zone = GymTime.ResolveZone("America/New_York").Value!;
        var late = new TimeOnly(23, 0);

        Assert.Equal(DateTimeOffset.MaxValue, GymTime.ToUtc(DateOnly.MaxValue, late, zone).Value);
        Assert.Equal(DateTimeOffset.MaxValue, GymTime.ToUtcLenient(DateOnly.MaxValue, late, zone));
    }

    /// <summary>A missing time zone is 422 Gym.TimeZoneRequired.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_zone_is_required(string? id)
    {
        var result = GymTime.ResolveZone(id);

        Assert.True(result.IsFailure);
        Assert.Equal("Gym.TimeZoneRequired", result.Error.Code);
    }

    /// <summary>An id that is not an IANA zone is 422 Gym.TimeZoneInvalid, never an exception.</summary>
    [Fact]
    public void Unknown_zone_is_invalid()
    {
        var result = GymTime.ResolveZone("Mars/Olympus_Mons");

        Assert.True(result.IsFailure);
        Assert.Equal("Gym.TimeZoneInvalid", result.Error.Code);
    }

    /// <summary>Dates are ddMMyyyy and times HH:mm; anything else is refused.</summary>
    [Fact]
    public void Formats_round_trip_and_reject_other_shapes()
    {
        Assert.Equal("17122026", GymFormats.FormatDate(new DateOnly(2026, 12, 17)));
        Assert.Equal("07:30", GymFormats.FormatTime(new TimeOnly(7, 30, 45)));

        Assert.True(GymFormats.TryParseDate("17122026", out var date));
        Assert.Equal(new DateOnly(2026, 12, 17), date);
        Assert.True(GymFormats.TryParseTime("07:30", out var time));
        Assert.Equal(new TimeOnly(7, 30), time);

        Assert.False(GymFormats.TryParseDate("2026-12-17", out _));
        Assert.False(GymFormats.TryParseDate("32122026", out _));
        Assert.False(GymFormats.TryParseDate(null, out _));
        Assert.False(GymFormats.TryParseTime("7:30pm", out _));
        Assert.False(GymFormats.TryParseTime("24:00", out _));
    }

    /// <summary>The helper formats are the same patterns the JSON converters use, so the API has one spelling of each.</summary>
    [Fact]
    public void Formats_match_the_json_converters()
    {
        Assert.Equal(DateOnlyFormatConverter.Format, GymFormats.DateFormat);
        Assert.Equal(TimeOnlyFormatConverter.Format, GymFormats.TimeFormat);
    }
}
