using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One session of the staff timetable with the names the screen shows.</summary>
public sealed record StaffSessionRow(
    Session Session,
    string? CoachFirstName,
    string? CoachLastName,
    string? CoachUsername,
    string? CoachAvatarUrl,
    string? SpaceName,
    int Booked);

/// <summary>One session of a service as a member sees it: the staff row plus the member's own open booking, if any.</summary>
public sealed record MemberSessionRow(StaffSessionRow Row, Guid? MyBookingId, BookingStatus? MyBookingStatus);

/// <summary>Sessions, series and the checks that need other sessions. Every read is subject to the tenancy filter.</summary>
public interface ISessionRepository
{
    /// <summary>
    /// Runs <paramref name="work"/> in one transaction holding locks, always in this order: first the rows of
    /// <paramref name="sessionIds"/> (<c>SELECT ... FOR UPDATE</c>, sorted by id), then the coach, then the space (advisory locks).
    /// Everything that changes the places of a session (booking, approving, lowering the capacity, cancelling the session)
    /// takes the session row first, so those writes run in turn. Read and track a session only inside <paramref name="work"/>:
    /// a session already tracked before the lock may hold values that changed while waiting. Commits only when the result succeeds.
    /// </summary>
    Task<Result<T>> RunExclusiveAsync<T>(
        Guid workspaceId, Guid? coachUserId, Guid? spaceId, IReadOnlyCollection<Guid> sessionIds, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default);

    /// <summary>Tracked session of the session gym, or null. Call it inside <c>RunExclusiveAsync</c> after the lock.</summary>
    Task<Session?> GetSessionAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Not tracked: the session as it is now, to learn its coach and space before taking the locks.</summary>
    Task<Session?> PeekSessionAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Not tracked: ids of the scheduled sessions of a series that start after <paramref name="now"/>.</summary>
    Task<List<Guid>> ListFutureSessionIdsOfSeriesAsync(Guid seriesId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Locks the series row until the transaction ends. Call it inside <c>RunExclusiveAsync</c>, before reading the series again.</summary>
    Task LockSeriesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SessionSeries?> GetSeriesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Space?> GetSpaceAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Is the coach in another scheduled session that overlaps this time?</summary>
    Task<bool> CoachIsBusyAsync(Guid coachUserId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default);

    /// <summary>How many other scheduled sessions use the space at the same time.</summary>
    Task<int> CountInSpaceAsync(Guid spaceId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Not tracked: ids of the not cancelled sessions starting in [<paramref name="from"/>, <paramref name="to"/>) where the member holds a
    /// booking that a check-in makes Attended (Approved, or a NoShow no staff member set).
    /// </summary>
    Task<List<Guid>> ListAttendanceSessionIdsAsync(Guid memberUserId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken = default);

    /// <summary>Tracked: those bookings in <paramref name="sessionIds"/>. Call it inside <c>RunExclusiveAsync</c> after the lock.</summary>
    Task<List<Booking>> ListAttendanceBookingsAsync(Guid memberUserId, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tracked bookings of these sessions that are still open: Requested, Approved, CancelRequested, and Attended while the session has
    /// not started (a check-in marks it early).
    /// </summary>
    Task<List<Booking>> ListOpenBookingsAsync(IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken = default);

    /// <summary>Tracked scheduled sessions of a series that start after <paramref name="now"/>.</summary>
    Task<List<Session>> ListFutureOfSeriesAsync(Guid seriesId, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<List<StaffSessionRow>> ListStaffAsync(
        DateTimeOffset from, DateTimeOffset to, Guid? serviceId, Guid? coachUserId, Guid? spaceId, SessionStatus? status,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Not tracked: the sessions of one service that start in [<paramref name="from"/>, <paramref name="to"/>), soonest first, with the
    /// places taken and the caller's own open booking (Requested, Approved, CancelRequested or Attended; the newest if several). One query.
    /// </summary>
    Task<List<MemberSessionRow>> ListForMemberAsync(
        Guid serviceId, DateTimeOffset from, DateTimeOffset to, Guid? coachUserId, Guid memberUserId, CancellationToken cancellationToken = default);

    /// <summary>Does the member hold a Requested, Approved, CancelRequested or Attended booking for the session?</summary>
    Task<bool> HasOpenBookingAsync(Guid sessionId, Guid memberUserId, CancellationToken cancellationToken = default);

    /// <summary>Places held in a session: bookings Approved, CancelRequested or Attended (<c>BookingStatusRules.HoldsPlace</c>).</summary>
    Task<int> CountTakenAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>Not tracked: the sessions where the member holds an open booking (Requested, Approved, CancelRequested, Attended) and that are still scheduled and start after <paramref name="now"/>, to lock them first.</summary>
    Task<List<Guid>> ListFutureOpenBookingSessionIdsOfMemberAsync(Guid memberUserId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Tracked: the open bookings the member holds in scheduled sessions that start after <paramref name="now"/>.</summary>
    Task<List<Booking>> ListFutureOpenBookingsOfMemberAsync(Guid memberUserId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Does the person coach a scheduled session that starts after <paramref name="now"/>?</summary>
    Task<bool> HasFutureSessionsAsCoachAsync(Guid coachUserId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Not tracked: a booking of the session gym, or null. Only to learn its session before the lock.</summary>
    Task<Booking?> PeekBookingAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Tracked booking of the session gym, or null. Call it inside <c>RunExclusiveAsync</c> after the lock.</summary>
    Task<Booking?> GetBookingAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(Booking booking);

    void Add(Session session);

    void Add(SessionSeries series);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
