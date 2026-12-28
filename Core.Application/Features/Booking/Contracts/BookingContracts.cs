using System.Text.Json.Serialization;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Booking.Contracts;

/// <summary>Kind of service (ER: <c>Services.Kind</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ServiceKind>))]
public enum ServiceKind
{
    Class,
    Personal,
}

/// <summary>State of one session (ER: <c>Sessions.Status</c>).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SessionStatus>))]
public enum SessionStatus
{
    Scheduled,
    Cancelled,
    Done,
}

/// <summary>The eight booking states, named as in docs/gym/api-contract.md (M3).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<BookingStatus>))]
public enum BookingStatus
{
    Requested,
    Approved,
    Rejected,
    Withdrawn,
    CancelRequested,
    Cancelled,
    Attended,
    NoShow,
}

/// <summary>Which of the caller's bookings <c>GET /me/bookings</c> lists.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MyBookingView>))]
public enum MyBookingView
{
    Upcoming,
    Pending,
    History,
}

/// <summary>A coach as a service shows them. <see cref="Title"/> is free text such as "Head coach".</summary>
public sealed record CoachRef(Guid UserId, string DisplayName, string? AvatarUrl, string? Title);

/// <summary>
/// The next bookable session of a service. <see cref="LocalDate"/> and <see cref="LocalStartTime"/> are the gym's wall clock,
/// null only for a gym without a usable time zone.
/// </summary>
public sealed record NextSessionDto(Guid Id, DateTimeOffset StartsAt, DateOnly? LocalDate, TimeOnly? LocalStartTime, int SpotsLeft);

/// <summary>
/// One row of <c>GET /services</c>. <see cref="Price"/> null means "Included".
/// <see cref="IsActive"/> is false only for <c>services.manage</c>, who also sees inactive services.
/// </summary>
public sealed record ServiceListItemDto(
    Guid Id,
    string Name,
    ServiceKind Kind,
    string? Description,
    int DurationMinutes,
    decimal? Price,
    bool RequiresApproval,
    IReadOnlyList<CoachRef> Coaches,
    NextSessionDto? NextSession,
    bool IsActive);

/// <summary>One service: the list fields plus capacity, space and whether a coach is needed. Also returned by create and update.</summary>
public sealed record ServiceDto(
    Guid Id,
    string Name,
    ServiceKind Kind,
    string? Description,
    int DurationMinutes,
    decimal? Price,
    bool RequiresApproval,
    IReadOnlyList<CoachRef> Coaches,
    NextSessionDto? NextSession,
    bool IsActive,
    int DefaultCapacity,
    string? SpaceName,
    bool RequiresCoach);

/// <summary>Body of <c>POST /services</c> and <c>PUT /services/{id}</c>. A service is switched off with IsActive, never deleted.</summary>
public sealed record SaveServiceRequest(
    string Name,
    ServiceKind Kind,
    string? Description,
    int DurationMinutes,
    int DefaultCapacity,
    bool RequiresCoach,
    bool RequiresApproval,
    decimal? Price,
    bool IsActive);

/// <summary>One session as a member sees it, with the caller's own booking if any.</summary>
public sealed record ServiceSessionDto(
    Guid Id,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    MemberRef? Coach,
    string? SpaceName,
    int Capacity,
    int SpotsLeft,
    SessionStatus Status,
    Guid? MyBookingId,
    BookingStatus? MyBookingStatus);

/// <summary>One session in the staff schedule: the member fields plus service, series and booked count.</summary>
public sealed record StaffSessionDto(
    Guid Id,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    MemberRef? Coach,
    string? SpaceName,
    int Capacity,
    int SpotsLeft,
    SessionStatus Status,
    Guid? MyBookingId,
    BookingStatus? MyBookingStatus,
    Guid ServiceId,
    Guid? SeriesId,
    int BookedCount);

/// <summary>Body of <c>POST /bookings</c>.</summary>
public sealed record CreateBookingRequest(Guid SessionId, string? Note);

/// <summary>The session a booking is for, as the confirmation screen shows it.</summary>
public sealed record BookingSessionSummaryDto(
    Guid SessionId,
    string ServiceName,
    DateTimeOffset StartsAt,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    string? CoachName,
    string? SpaceName);

/// <summary>A new booking: Requested, or Approved at once when the service needs no approval.</summary>
public sealed record BookingCreatedDto(Guid Id, BookingStatus Status, BookingSessionSummaryDto Session);

/// <summary>One of the caller's bookings.</summary>
public sealed record MyBookingDto(
    Guid Id,
    BookingStatus Status,
    string ServiceName,
    ServiceKind Kind,
    string? CoachName,
    string? SpaceName,
    DateTimeOffset StartsAt,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    string? Note,
    bool CanWithdraw,
    bool CanCancel);

/// <summary>A booking's state after withdraw or cancel.</summary>
public sealed record BookingStateDto(Guid Id, BookingStatus Status);

/// <summary>One row of the staff bookings list.</summary>
public sealed record StaffBookingDto(
    Guid Id,
    BookingStatus Status,
    MemberRef Member,
    string ServiceName,
    DateTimeOffset StartsAt,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    string? CoachName,
    string? Note,
    string? DecidedByName,
    DateTimeOffset? DecidedAt);

/// <summary>Body of <c>PUT /bookings/{id}/status</c>: Approved, Rejected, Cancelled, Attended or NoShow.</summary>
public sealed record SetBookingStatusRequest(BookingStatus Status, string? Note);

/// <summary>A booking after a staff decision.</summary>
public sealed record BookingDecisionDto(Guid Id, BookingStatus Status, DateTimeOffset? DecidedAt);

/// <summary>Opening hours of a space on one weekday, gym-local.</summary>
public sealed record SpaceHoursDto(
    [property: JsonConverter(typeof(JsonStringEnumConverter<DayOfWeek>))] DayOfWeek DayOfWeek,
    TimeOnly OpensAt,
    TimeOnly ClosesAt);

/// <summary>A room or area that hosts sessions.</summary>
public sealed record SpaceDto(Guid Id, string Name, int ConcurrentSessions, int? SlotMinutes, bool IsActive, IReadOnlyList<SpaceHoursDto> Hours);

/// <summary>Body of <c>POST /spaces</c> and <c>PUT /spaces/{id}</c>; Hours replaces the whole set.</summary>
public sealed record SaveSpaceRequest(string Name, int ConcurrentSessions, int? SlotMinutes, bool IsActive, IReadOnlyList<SpaceHoursDto> Hours);

/// <summary>One weekly availability block of a coach, gym-local.</summary>
public sealed record AvailabilitySlotDto(
    [property: JsonConverter(typeof(JsonStringEnumConverter<DayOfWeek>))] DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime);

/// <summary>A coach's time off (UTC).</summary>
public sealed record TimeOffDto(Guid Id, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string? Reason);

/// <summary>A coach's weekly hours and time off.</summary>
public sealed record CoachAvailabilityDto(IReadOnlyList<AvailabilitySlotDto> Weekly, IReadOnlyList<TimeOffDto> TimeOff);

/// <summary>Body and response of <c>PUT /coaches/{userId}/availability</c>: replaces the weekly set.</summary>
public sealed record WeeklyAvailabilityDto(IReadOnlyList<AvailabilitySlotDto> Weekly);

/// <summary>Body of <c>POST /coaches/{userId}/time-off</c>.</summary>
public sealed record CreateTimeOffRequest(DateTimeOffset StartsAt, DateTimeOffset EndsAt, string? Reason);

/// <summary>Body of <c>POST /sessions</c>. RepeatUntil makes a weekly series (4 weeks are created now, a job adds the rest).</summary>
public sealed record CreateSessionRequest(
    Guid ServiceId,
    Guid? CoachUserId,
    Guid? SpaceId,
    DateOnly LocalDate,
    TimeOnly StartTime,
    int? Capacity,
    DateOnly? RepeatUntil);

/// <summary>What <c>POST /sessions</c> created: one session, or a series and its first sessions.</summary>
public sealed record SessionsCreatedDto(Guid? SessionId, Guid? SeriesId, IReadOnlyList<StaffSessionDto> Sessions);

/// <summary>Body of <c>PUT /sessions/{id}</c>: move one session; its bookings stay.</summary>
public sealed record UpdateSessionRequest(
    DateOnly LocalDate,
    TimeOnly StartTime,
    Guid? CoachUserId,
    Guid? SpaceId,
    int? Capacity,
    bool NotifyMembers);

/// <summary>Body of <c>POST /sessions/{id}/cancel</c> and <c>POST /session-series/{id}/cancel</c>.</summary>
public sealed record CancelSessionRequest(bool NotifyMembers, string? Reason);

/// <summary>A cancelled session and how many bookings were cancelled with it.</summary>
public sealed record SessionCancelledDto(Guid Id, SessionStatus Status, int BookingsCancelled);

/// <summary>A cancelled series and how many future sessions were cancelled.</summary>
public sealed record SeriesCancelledDto(Guid SeriesId, int SessionsCancelled);
