using System.Text.Json.Serialization;
using Core.Application.Features.Points.Contracts;

namespace Core.Application.Features.CheckIn.Contracts;

/// <summary>Whether a check-in counted (ER: <c>CheckIns.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CheckInStatus>))]
public enum CheckInStatus
{
    Accepted,
    Refused,
}

/// <summary>Why a check-in was refused (ER v4.2: <c>CheckIns.RefusalReason</c>, same names as the <c>CheckIn.*</c> error codes).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CheckInRefusalReason>))]
public enum CheckInRefusalReason
{
    LocationDenied,
    TooFar,
    QrInvalid,
    AlreadyToday,
}

/// <summary>How a check-in was made (ER: <c>CheckIns.Method</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CheckInMethod>))]
public enum CheckInMethod
{
    Qr,
    StaffCorrection,
}

/// <summary>Today's state for the check-in screen, plus the gym location and radius.</summary>
public sealed record CheckInStatusDto(
    bool CheckedInToday, DateTimeOffset? CheckedInAt, decimal? GymLatitude, decimal? GymLongitude, int RadiusMeters);

/// <summary>Body of <c>POST /check-ins</c>. Latitude and longitude are both empty when the location is denied.</summary>
public sealed record CreateCheckInRequest(string QrToken, decimal? Latitude, decimal? Longitude);

/// <summary>One line of the points earned for a check-in.</summary>
public sealed record PointsLineDto(string Label, int Points);

/// <summary>An accepted check-in with the points, the week and any new badges.</summary>
public sealed record CheckInResultDto(
    Guid Id,
    DateTimeOffset CheckedInAt,
    DateOnly LocalDate,
    int PointsEarned,
    IReadOnlyList<PointsLineDto> Breakdown,
    int Balance,
    int WeekVisits,
    int WeekTarget,
    int StreakWeeks,
    IReadOnlyList<EarnedBadgeDto> NewBadges);

/// <summary>One of the caller's check-ins.</summary>
public sealed record MyCheckInDto(Guid Id, DateTimeOffset CheckedInAt, int PointsEarned);

/// <summary>One row of the staff check-ins list.</summary>
public sealed record StaffCheckInDto(
    Guid Id,
    Guid UserId,
    string MemberName,
    DateTimeOffset CheckedInAt,
    DateOnly LocalDate,
    CheckInStatus Status,
    CheckInRefusalReason? RefusalReason,
    CheckInMethod Method,
    int? DistanceMeters,
    string? CorrectedByName,
    string? CorrectionReason);

/// <summary>Body of <c>POST /check-ins/corrections</c>: the member, the gym-local date and a reason (up to 200 characters).</summary>
public sealed record CheckInCorrectionRequest(Guid UserId, DateOnly LocalDate, string Reason);

/// <summary>The check-in staff entered.</summary>
public sealed record CheckInCorrectionDto(Guid Id, DateOnly LocalDate, CheckInMethod Method, int PointsEarned);

/// <summary>The gym's check-in QR token.</summary>
public sealed record CheckInQrDto(string QrToken, string GymName);

/// <summary>The gym's join code.</summary>
public sealed record JoinCodeDto(string JoinCode, bool JoinCodeActive);
