using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>
/// M3 sample data: four services, three spaces, two coaches, a weekly timetable and a few bookings.
/// Session ids are made from the service and the day (<c>6a1d0003-0003-4000-8000-SSyyyyMMddHH</c>), so a
/// session id read from one route is found again by the others.
/// </summary>
public static class BookingSamples
{
    /// <summary>Gym-local offset in December (Asia/Beirut, UTC+2). Real code converts with the gym's time zone.</summary>
    private static readonly TimeSpan LocalOffset = TimeSpan.FromHours(2);

    /// <summary>Second coach, only used by the M3 samples.</summary>
    public static readonly SampleMember Rana = new(Guid.Parse("6a1d0003-0000-4000-8000-000000000001"), "Rana", "Aziz", null, "Coach");

    public static readonly IReadOnlyList<SampleMember> Coaches = [Hadi, Rana];

    private static CoachRef CoachOf(SampleMember m, string title) => new(m.UserId, m.DisplayName, m.AvatarUrl, title);

    public static readonly CoachRef HadiCoach = CoachOf(Hadi, "Head coach");
    public static readonly CoachRef RanaCoach = CoachOf(Rana, "Spin and mobility coach");

    public static readonly SpaceDto StudioA = new(Guid.Parse("6a1d0003-0002-4000-8000-000000000001"), "Studio A", 1, null, true,
        [.. WeekHours(new TimeOnly(6, 0), new TimeOnly(22, 0)), new SpaceHoursDto(DayOfWeek.Sunday, new TimeOnly(8, 0), new TimeOnly(14, 0))]);

    public static readonly SpaceDto SpinRoom = new(Guid.Parse("6a1d0003-0002-4000-8000-000000000002"), "Spin room", 1, null, true,
        WeekHours(new TimeOnly(6, 0), new TimeOnly(21, 0)));

    public static readonly SpaceDto PtArea = new(Guid.Parse("6a1d0003-0002-4000-8000-000000000003"), "PT area", 2, 60, true,
        WeekHours(new TimeOnly(8, 0), new TimeOnly(20, 0)));

    public static readonly IReadOnlyList<SpaceDto> Spaces = [StudioA, SpinRoom, PtArea];

    private static IReadOnlyList<SpaceHoursDto> WeekHours(TimeOnly opens, TimeOnly closes) =>
        [.. new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday }
            .Select(d => new SpaceHoursDto(d, opens, closes))];

    /// <summary>A service plus the weekly slots the timetable generator uses.</summary>
    private sealed record Timetable(int Index, ServiceDto Service, SampleMember? Coach, SpaceDto? Space, TimeOnly Start, DayOfWeek[] Days);

    private static readonly Timetable[] Timetables =
    [
        new(1, new ServiceDto(Guid.Parse("6a1d0003-0001-4000-8000-000000000001"), "Yoga flow", ServiceKind.Class,
                "A slow, steady hour of mobility and breathing. All levels; mats are provided.", 60, null, false, [HadiCoach], null, true, 12, "Studio A", true),
            Hadi, StudioA, new TimeOnly(18, 0), [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday]),
        new(2, new ServiceDto(Guid.Parse("6a1d0003-0001-4000-8000-000000000002"), "Spin 45", ServiceKind.Class,
                "Forty-five minutes on the bike with intervals. Bring water and a towel.", 45, null, false, [RanaCoach], null, true, 16, "Spin room", true),
            Rana, SpinRoom, new TimeOnly(7, 30), [DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday]),
        new(3, new ServiceDto(Guid.Parse("6a1d0003-0001-4000-8000-000000000003"), "HIIT circuit", ServiceKind.Class,
                "Short, hard rounds with body weight and kettlebells.", 45, null, false, [HadiCoach], null, true, 14, "Studio A", true),
            Hadi, StudioA, new TimeOnly(19, 30), [DayOfWeek.Monday, DayOfWeek.Thursday]),
        new(4, new ServiceDto(Guid.Parse("6a1d0003-0001-4000-8000-000000000004"), "Personal training", ServiceKind.Personal,
                "One hour one-to-one with a coach. Staff confirm each request.", 60, 35.00m, true, [HadiCoach, RanaCoach], null, true, 1, "PT area", true),
            Hadi, PtArea, new TimeOnly(10, 0),
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday]),
    ];

    /// <summary>Weekly series id of a timetable row.</summary>
    private static Guid SeriesId(int index) => Guid.Parse($"6a1d0003-0005-4000-8000-0000000000{index:D2}");

    private static readonly Lazy<IReadOnlyList<ServiceDto>> LazyServices =
        new(() => [.. Timetables.Select(t => t.Service with { NextSession = NextSession(t) })]);

    /// <summary>The services with their next session. Lazy: the timetable reads the bookings, which are set up further down.</summary>
    public static IReadOnlyList<ServiceDto> Services => LazyServices.Value;

    public static ServiceDto Service(Guid id) => Services.FirstOrDefault(s => s.Id == id) ?? Services[0] with { Id = id };

    public static ServiceListItemDto Row(ServiceDto s) =>
        new(s.Id, s.Name, s.Kind, s.Description, s.DurationMinutes, s.Price, s.RequiresApproval, s.Coaches, s.NextSession, s.IsActive);

    /// <summary>Id of the session of timetable row <paramref name="index"/> on <paramref name="day"/>.</summary>
    private static Guid SessionId(int index, DateOnly day, TimeOnly start) =>
        Guid.Parse($"6a1d0003-0003-4000-8000-{index:D2}{day:yyyyMMdd}{start.Hour:D2}");

    private static NextSessionDto? NextSession(Timetable t)
    {
        var next = Generate(t, Today.AddDays(1), Today.AddDays(7)).FirstOrDefault();
        return next is null ? null : new NextSessionDto(next.Id, next.StartsAt, next.SpotsLeft);
    }

    private static IEnumerable<StaffSessionDto> Generate(Timetable t, DateOnly from, DateOnly to)
    {
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            if (!t.Days.Contains(day.DayOfWeek))
                continue;
            var id = SessionId(t.Index, day, t.Start);
            var starts = new DateTimeOffset(day.ToDateTime(t.Start), LocalOffset).ToUniversalTime();
            var capacity = t.Service.DefaultCapacity;
            var booked = capacity == 1 ? day.Day % 2 : Math.Min(capacity, (day.Day + t.Index * 3) % capacity + 2);
            var mine = MyBookings.FirstOrDefault(b => b.SessionId == id);
            yield return new StaffSessionDto(id, starts, starts.AddMinutes(t.Service.DurationMinutes), day, t.Start,
                t.Coach?.Ref, t.Space?.Name, capacity, capacity - booked, day < Today ? SessionStatus.Done : SessionStatus.Scheduled,
                mine?.Booking.Id, mine?.Booking.Status, t.Service.Id, SeriesId(t.Index), booked);
        }
    }

    /// <summary>The staff timetable between two gym-local dates (at most 31 days), optionally for one service or coach.</summary>
    public static IReadOnlyList<StaffSessionDto> Sessions(DateOnly from, DateOnly to, Guid? serviceId = null, Guid? coachUserId = null)
    {
        if (to > from.AddDays(30))
            to = from.AddDays(30);
        return [.. Timetables
            .Where(t => serviceId is null || t.Service.Id == serviceId)
            .SelectMany(t => Generate(t, from, to))
            .Where(s => coachUserId is null || s.Coach?.UserId == coachUserId)
            .OrderBy(s => s.StartsAt)];
    }

    public static ServiceSessionDto ForMember(StaffSessionDto s) =>
        new(s.Id, s.StartsAt, s.EndsAt, s.LocalDate, s.LocalStartTime, s.Coach, s.SpaceName, s.Capacity, s.SpotsLeft, s.Status,
            s.MyBookingId, s.MyBookingStatus);

    /// <summary>Finds a generated session by id; an unknown id falls back to tomorrow's first session.</summary>
    public static StaffSessionDto Session(Guid id)
    {
        var text = id.ToString("N");
        if (text.StartsWith("6a1d0003000340008000", StringComparison.Ordinal)
            && int.TryParse(text[20..22], out var index)
            && DateOnly.TryParseExact(text[22..30], "yyyyMMdd", out var day))
        {
            var t = Timetables.FirstOrDefault(x => x.Index == index);
            var found = t is null ? null : Generate(t, day, day).FirstOrDefault();
            if (found is not null)
                return found;
        }
        return Sessions(Today.AddDays(1), Today.AddDays(1))[0] with { Id = id };
    }

    public static string ServiceName(StaffSessionDto s) => Service(s.ServiceId).Name;

    public static BookingSessionSummaryDto Summary(StaffSessionDto s) =>
        new(s.Id, ServiceName(s), s.StartsAt, s.LocalDate, s.LocalStartTime, s.Coach?.DisplayName, s.SpaceName);

    /// <summary>A sample booking with the member and the session it is for.</summary>
    public sealed record SampleBooking(SampleMember Member, Guid SessionId, StaffBookingDto Booking);

    private static SampleBooking Book(int n, SampleMember member, int serviceIndex, DateOnly day, BookingStatus status, string? note = null,
        SampleMember? decidedBy = null)
    {
        var t = Timetables.First(x => x.Index == serviceIndex);
        var sessionId = SessionId(serviceIndex, day, t.Start);
        var starts = new DateTimeOffset(day.ToDateTime(t.Start), LocalOffset).ToUniversalTime();
        var decided = decidedBy is null ? (DateTimeOffset?)null : Now.AddHours(-n);
        return new SampleBooking(member, sessionId, new StaffBookingDto(Guid.Parse($"6a1d0003-0004-4000-8000-0000000000{n:D2}"), status,
            member.Ref, t.Service.Name, starts, day, t.Start, t.Coach?.DisplayName, note, decidedBy?.DisplayName, decided));
    }

    /// <summary>Layla's bookings (the sample caller of the member routes).</summary>
    public static readonly IReadOnlyList<SampleBooking> MyBookings =
    [
        Book(1, Layla, 1, new DateOnly(2026, 12, 18), BookingStatus.Approved),
        Book(2, Layla, 4, new DateOnly(2026, 12, 19), BookingStatus.Requested, "First session, I'd like to work on squat form."),
        Book(3, Layla, 2, new DateOnly(2026, 12, 15), BookingStatus.Attended),
        Book(4, Layla, 3, new DateOnly(2026, 12, 14), BookingStatus.NoShow, decidedBy: Maya),
        Book(5, Layla, 2, new DateOnly(2026, 12, 10), BookingStatus.Cancelled),
    ];

    /// <summary>Every booking the staff list shows.</summary>
    public static readonly IReadOnlyList<SampleBooking> AllBookings =
    [
        .. MyBookings,
        Book(6, Omar, 1, new DateOnly(2026, 12, 18), BookingStatus.Approved),
        Book(7, Sara, 4, new DateOnly(2026, 12, 21), BookingStatus.Requested, "Knee rehab, please go easy."),
        Book(8, Karim, 2, new DateOnly(2026, 12, 17), BookingStatus.CancelRequested, "Stuck at work, sorry."),
        Book(9, Nour, 1, new DateOnly(2026, 12, 18), BookingStatus.Approved),
        Book(10, Rami, 4, new DateOnly(2026, 12, 18), BookingStatus.Rejected, decidedBy: Hadi),
    ];

    public static MyBookingDto Mine(SampleBooking b)
    {
        var s = b.Booking;
        var kind = Services.First(x => x.Name == s.ServiceName).Kind;
        var upcoming = s.StartsAt > Now;
        return new MyBookingDto(s.Id, s.Status, s.ServiceName, kind, s.CoachName, Session(b.SessionId).SpaceName, s.StartsAt, s.LocalDate,
            s.LocalStartTime, s.Note, s.Status == BookingStatus.Requested, upcoming && s.Status == BookingStatus.Approved);
    }

    /// <summary>Layla's bookings for one view of <c>GET /me/bookings</c>.</summary>
    public static IReadOnlyList<MyBookingDto> MyView(MyBookingView view) => [.. MyBookings.Select(Mine).Where(b => view switch
    {
        MyBookingView.Pending => b.Status is BookingStatus.Requested or BookingStatus.CancelRequested,
        MyBookingView.Upcoming => b.Status == BookingStatus.Approved && b.StartsAt > Now,
        _ => b.StartsAt <= Now || b.Status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.Withdrawn,
    })];

    public static StaffBookingDto Booking(Guid id) =>
        AllBookings.FirstOrDefault(b => b.Booking.Id == id)?.Booking ?? AllBookings[0].Booking with { Id = id };

    public static readonly CoachAvailabilityDto HadiAvailability = new(
        [
            .. new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday }
                .SelectMany(d => new[]
                {
                    new AvailabilitySlotDto(d, new TimeOnly(9, 0), new TimeOnly(13, 0)),
                    new AvailabilitySlotDto(d, new TimeOnly(17, 0), new TimeOnly(21, 0)),
                }),
            new AvailabilitySlotDto(DayOfWeek.Saturday, new TimeOnly(9, 0), new TimeOnly(12, 0)),
        ],
        [
            new TimeOffDto(Guid.Parse("6a1d0003-0006-4000-8000-000000000001"),
                new DateTimeOffset(2026, 12, 24, 0, 0, 0, LocalOffset).ToUniversalTime(),
                new DateTimeOffset(2026, 12, 27, 0, 0, 0, LocalOffset).ToUniversalTime(), "Holidays"),
        ]);
}
