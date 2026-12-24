using Core.Application.Common.GymTime;
using Core.Application.Features.Booking;
using Core.Domain.Bookings;
using Xunit;

namespace Core.Test;

/// <summary>
/// Pure unit tests (no Docker) for the coach-hours rule. Asia/Beirut: UTC+2 in winter, UTC+3 in summer; in 2026 clocks
/// go 00:00 to 01:00 on Sunday 29 March and 00:00 back to 23:00 (the evening before) on 25 October.
/// </summary>
public sealed class CoachScheduleRuleTests
{
    private static readonly TimeZoneInfo Beirut = GymTime.ResolveZone("Asia/Beirut").Value!;

    private static DateTimeOffset Utc(int month, int day, int hour, int minute = 0) => new(2026, month, day, hour, minute, 0, TimeSpan.Zero);

    private static CoachAvailability Block(DayOfWeek day, int from, int to) =>
        new() { DayOfWeek = day, StartTime = new TimeOnly(from, 0), EndTime = new TimeOnly(to, 0) };

    private static CoachScheduleStatus Check(
        DateTimeOffset start, int minutes, CoachAvailability[] weekly, params CoachTimeOff[] timeOff) =>
        CoachScheduleRule.Check(start, start.AddMinutes(minutes), Beirut, weekly, timeOff);

    /// <summary>Monday 15 June, hours 09:00 to 12:00 gym time (06:00 to 09:00 UTC): inside is Ok, over either edge is outside.</summary>
    [Theory]
    [InlineData(6, 0, 60, CoachScheduleStatus.Ok)]
    [InlineData(8, 0, 60, CoachScheduleStatus.Ok)]
    [InlineData(5, 30, 60, CoachScheduleStatus.OutsideCoachHours)]
    [InlineData(8, 30, 60, CoachScheduleStatus.OutsideCoachHours)]
    [InlineData(6, 0, 0, CoachScheduleStatus.OutsideCoachHours)]
    public void Session_must_fit_inside_the_block(int hour, int minute, int length, CoachScheduleStatus expected) =>
        Assert.Equal(expected, Check(Utc(6, 15, hour, minute), length, [Block(DayOfWeek.Monday, 9, 12)]));

    /// <summary>The weekday is the gym-local one: 22:00 UTC on Sunday is 01:00 Monday in Beirut.</summary>
    [Fact]
    public void Weekday_is_the_gym_local_day()
    {
        Assert.Equal(CoachScheduleStatus.Ok, Check(Utc(6, 14, 22), 60, [Block(DayOfWeek.Monday, 1, 3)]));
        Assert.Equal(CoachScheduleStatus.OutsideCoachHours, Check(Utc(6, 14, 22), 60, [Block(DayOfWeek.Sunday, 1, 23)]));
    }

    /// <summary>Blocks that touch count as one; a gap between them does not.</summary>
    [Fact]
    public void Touching_blocks_count_as_one()
    {
        // 11:00 to 13:00 gym time on Monday 15 June.
        var start = Utc(6, 15, 8);

        Assert.Equal(CoachScheduleStatus.Ok,
            Check(start, 120, [Block(DayOfWeek.Monday, 12, 14), Block(DayOfWeek.Monday, 9, 12)]));
        Assert.Equal(CoachScheduleStatus.OutsideCoachHours,
            Check(start, 180, [Block(DayOfWeek.Monday, 9, 12), Block(DayOfWeek.Monday, 13, 15)]));
    }

    /// <summary>Any overlap with time off is refused; time off that only touches the session is not.</summary>
    [Theory]
    [InlineData(6, 30, 7, CoachScheduleStatus.CoachTimeOff)]
    [InlineData(5, 0, 10, CoachScheduleStatus.CoachTimeOff)]
    [InlineData(5, 0, 6, CoachScheduleStatus.Ok)]
    [InlineData(7, 0, 8, CoachScheduleStatus.Ok)]
    public void Time_off_is_refused_when_it_overlaps(int fromHour, int fromMinute, int toHour, CoachScheduleStatus expected)
    {
        var timeOff = new CoachTimeOff { StartsAt = Utc(6, 15, fromHour, fromMinute), EndsAt = Utc(6, 15, toHour) };

        Assert.Equal(expected, Check(Utc(6, 15, 6), 60, [Block(DayOfWeek.Monday, 9, 12)], timeOff));
    }

    /// <summary>When both apply, outside the hours is reported.</summary>
    [Fact]
    public void Outside_hours_wins_over_time_off()
    {
        var timeOff = new CoachTimeOff { StartsAt = Utc(6, 15, 0), EndsAt = Utc(6, 16, 0) };

        Assert.Equal(CoachScheduleStatus.OutsideCoachHours, Check(Utc(6, 15, 15), 60, [Block(DayOfWeek.Monday, 9, 12)], timeOff));
    }

    /// <summary>Spring-forward Sunday: 09:00 gym time is 06:00 UTC, an hour earlier than the Sunday before.</summary>
    [Fact]
    public void Daylight_saving_day_uses_the_new_offset()
    {
        CoachAvailability[] weekly = [Block(DayOfWeek.Sunday, 9, 12)];

        Assert.Equal(CoachScheduleStatus.Ok, Check(Utc(3, 29, 6), 60, weekly));
        Assert.Equal(CoachScheduleStatus.OutsideCoachHours, Check(Utc(3, 29, 9), 60, weekly));
        Assert.Equal(CoachScheduleStatus.OutsideCoachHours, Check(Utc(3, 22, 6), 60, weekly));
    }

    /// <summary>A block over the skipped hour is as long as the real time in it: 00:00 to 02:00 on 29 March lasts one hour.</summary>
    [Fact]
    public void Block_across_the_spring_gap_is_shorter()
    {
        CoachAvailability[] weekly = [Block(DayOfWeek.Sunday, 0, 2)];

        Assert.Equal(CoachScheduleStatus.Ok, Check(Utc(3, 28, 22), 60, weekly));
        Assert.Equal(CoachScheduleStatus.OutsideCoachHours, Check(Utc(3, 28, 22), 120, weekly));
    }

    /// <summary>Autumn Sunday: the clocks are back to UTC+2 by 09:00, so 09:00 gym time is 07:00 UTC.</summary>
    [Fact]
    public void Day_after_the_clocks_go_back_uses_winter_offset()
    {
        CoachAvailability[] weekly = [Block(DayOfWeek.Sunday, 9, 12)];

        Assert.Equal(CoachScheduleStatus.Ok, Check(Utc(10, 25, 7), 180, weekly));
        Assert.Equal(CoachScheduleStatus.OutsideCoachHours, Check(Utc(10, 25, 6), 60, weekly));
    }
}
