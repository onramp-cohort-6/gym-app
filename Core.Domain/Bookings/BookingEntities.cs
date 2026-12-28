using Core.Domain.Common;

namespace Core.Domain.Bookings;

/// <summary>Kind of service (ER: <c>Services.Kind</c>).</summary>
public enum ServiceKind
{
    Class = 1,
    Personal = 2,
}

/// <summary>State of one session (ER: <c>Sessions.Status</c>).</summary>
public enum SessionStatus
{
    Scheduled = 1,
    Cancelled = 2,
    Done = 3,
}

/// <summary>The eight booking states (ER v4.2, same names as the API contract).</summary>
public enum BookingStatus
{
    /// <summary>The member asked; staff have not answered yet (or the service needs no approval and it is about to be approved).</summary>
    Requested = 1,
    Approved = 2,
    Rejected = 3,

    /// <summary>The member took back a request before staff answered.</summary>
    Withdrawn = 4,

    /// <summary>The member asked to cancel an approved booking; staff decide.</summary>
    CancelRequested = 5,
    Cancelled = 6,
    Attended = 7,
    NoShow = 8,
}

/// <summary>Who created a booking request (ER: <c>Bookings.Source</c>).</summary>
public enum BookingSource
{
    Member = 1,

    /// <summary>Created by the AI coach from an accepted plan item.</summary>
    AiCoach = 2,
}

/// <summary>A room or area of one gym that hosts sessions (studio, PT area, weight floor).</summary>
public sealed class Space : AuditableEntity, IGymScoped
{
    public const int NameMaxLength = 100;

    public Guid WorkspaceId { get; set; }

    /// <summary>Unique within the gym.</summary>
    public string Name { get; set; } = null!;

    /// <summary>How many sessions the space holds at the same time.</summary>
    public int ConcurrentSessions { get; set; } = 1;

    /// <summary>Fixed block length in minutes; null = any length.</summary>
    public int? SlotMinutes { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Opening hours; saving a space replaces the whole set.</summary>
    public List<SpaceHours> Hours { get; set; } = [];
}

/// <summary>When a space is open on one day of the week, in gym-local time.</summary>
public sealed class SpaceHours : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid SpaceId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
}

/// <summary>Something members can book: a class or a personal session.</summary>
public sealed class Service : AuditableEntity, IGymScoped
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 2000;

    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = null!;
    public ServiceKind Kind { get; set; }
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }

    /// <summary>Places per session unless the session sets its own; 1 for personal training.</summary>
    public int DefaultCapacity { get; set; } = 1;

    public bool RequiresCoach { get; set; }

    /// <summary>When false, a request is approved at once.</summary>
    public bool RequiresApproval { get; set; } = true;

    /// <summary>Shown only; money is handled outside the app.</summary>
    public decimal? Price { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>One weekly block when a coach can take sessions, in gym-local time.</summary>
public sealed class CoachAvailability : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid CoachUserId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

/// <summary>A period when a coach is away (UTC).</summary>
public sealed class CoachTimeOff : AuditableEntity, IGymScoped
{
    public const int ReasonMaxLength = 200;

    public Guid WorkspaceId { get; set; }
    public Guid CoachUserId { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public string? Reason { get; set; }
}

/// <summary>A weekly repeating session; a job creates its sessions ahead of time.</summary>
public sealed class SessionSeries : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid ServiceId { get; set; }

    /// <summary>Null when the service needs no coach.</summary>
    public Guid? CoachUserId { get; set; }

    public Guid? SpaceId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }

    /// <summary>Gym-local start time.</summary>
    public TimeOnly StartTime { get; set; }

    /// <summary>Last date (gym-local) that may get a session.</summary>
    public DateOnly RepeatUntil { get; set; }

    /// <summary>Places per session; null = the service's default.</summary>
    public int? Capacity { get; set; }

    /// <summary>Set when staff cancel the series; the job then creates no more sessions.</summary>
    public DateTimeOffset? CancelledAt { get; set; }

    /// <summary>The last gym-local date the series was generated for, so a moved session is not made again (M3.9-B).</summary>
    public DateOnly? GeneratedThrough { get; set; }
}

/// <summary>One dated occurrence of a service (UTC times).</summary>
public sealed class Session : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid ServiceId { get; set; }

    /// <summary>Null when the service needs no coach.</summary>
    public Guid? CoachUserId { get; set; }

    public Guid? SpaceId { get; set; }

    /// <summary>The series that created it; null for a one-off session.</summary>
    public Guid? SeriesId { get; set; }

    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int Capacity { get; set; }
    public SessionStatus Status { get; set; } = SessionStatus.Scheduled;
}

/// <summary>A member's request for a place in a session. Keeps its history after the member leaves the gym.</summary>
public sealed class Booking : AuditableEntity, IGymScoped
{
    public const int NoteMaxLength = 500;

    public Guid WorkspaceId { get; set; }
    public Guid SessionId { get; set; }
    public Guid MemberUserId { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Requested;

    /// <summary>Staff member who approved, rejected or cancelled it.</summary>
    public Guid? DecidedByUserId { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }
    public string? Note { get; set; }
    public BookingSource Source { get; set; } = BookingSource.Member;

    /// <summary>The accepted check-in that proves attendance. Foreign key to <c>CheckIns</c> (added by M4.0-B).</summary>
    public Guid? CheckInId { get; set; }

    /// <summary>The session start the 24-hour reminder was sent for; another start means it is due again.</summary>
    public DateTimeOffset? Reminder24hFor { get; set; }

    /// <summary>The same for the 1-hour reminder.</summary>
    public DateTimeOffset? Reminder1hFor { get; set; }
}
