using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.Points.Contracts;
using static Core.Api.Stubs.Samples.GymSamples;

namespace Core.Api.Stubs.Samples;

/// <summary>M4 check-in sample data (<c>6a1d0004-0001-…</c>). Layla has not checked in today, so a check-in is accepted.</summary>
public static class CheckInSamples
{
    public const int RadiusMeters = 150;
    public const string QrToken = "gqr_7Fh2kQ9xN4mT8pW3";
    public const string RotatedQrToken = "gqr_9Lm3vR6yB2cX5nZ8";
    public const string JoinCode = "K7MP4XRT";

    public static readonly CheckInStatusDto Status = new(false, null, Latitude, Longitude, RadiusMeters);

    private static DateTimeOffset At(int day, int hour, int minute) => new(2026, 12, day, hour, minute, 0, TimeSpan.Zero);

    public static readonly IReadOnlyList<MyCheckInDto> LaylaCheckIns =
    [
        new(Guid.Parse("6a1d0004-0001-4000-8000-000000000001"), At(15, 5, 22), 10),
        new(Guid.Parse("6a1d0004-0001-4000-8000-000000000002"), At(14, 17, 18), 10),
        new(Guid.Parse("6a1d0004-0001-4000-8000-000000000003"), At(11, 5, 31), 50),
        new(Guid.Parse("6a1d0004-0001-4000-8000-000000000004"), At(10, 16, 2), 35),
        new(Guid.Parse("6a1d0004-0001-4000-8000-000000000005"), At(8, 5, 40), 10),
        new(Guid.Parse("6a1d0004-0001-4000-8000-000000000006"), At(7, 16, 55), 10),
    ];

    private static StaffCheckInDto Row(int n, SampleMember m, DateTimeOffset at, CheckInStatus status, CheckInRefusalReason? reason = null,
        CheckInMethod method = CheckInMethod.Qr, int? distance = 20, SampleMember? correctedBy = null, string? why = null) =>
        new(Guid.Parse($"6a1d0004-0001-4000-8000-0000000001{n:D2}"), m.UserId, m.DisplayName, at, DateOnly.FromDateTime(at.AddHours(2).Date),
            status, reason, method, distance, correctedBy?.DisplayName, why);

    /// <summary>Today's and yesterday's check-ins as staff see them, newest first.</summary>
    public static readonly IReadOnlyList<StaffCheckInDto> Staff =
    [
        Row(1, Omar, At(17, 5, 4), CheckInStatus.Accepted, distance: 12),
        Row(2, Karim, At(17, 4, 58), CheckInStatus.Refused, CheckInRefusalReason.TooFar, distance: 840),
        Row(3, Sara, At(17, 4, 41), CheckInStatus.Accepted, distance: 35),
        Row(4, Rami, At(16, 16, 20), CheckInStatus.Refused, CheckInRefusalReason.LocationDenied, distance: null),
        Row(5, Nour, At(16, 15, 0), CheckInStatus.Accepted, method: CheckInMethod.StaffCorrection, distance: null, correctedBy: Maya,
            why: "Phone battery died at the door."),
        Row(6, Layla, At(15, 5, 22), CheckInStatus.Accepted, distance: 18),
    ];

    /// <summary>The result of Layla's third visit this week.</summary>
    public static readonly CheckInResultDto Accepted = new(Guid.Parse("6a1d0004-0001-4000-8000-0000000000ff"), Now, Today, 35,
        [new PointsLineDto("Check-in", 10), new PointsLineDto("3rd visit this week", 25)], PointsSamples.LaylaBalance + 35, 3, 3, 5, []);
}
