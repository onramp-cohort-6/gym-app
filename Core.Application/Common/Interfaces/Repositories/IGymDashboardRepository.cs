namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>The counted tiles of one gym's dashboard.</summary>
public sealed record GymDashboardCounts(int Members, int CheckIns, int Bookings, int OpenReports, int ComebackReturned, int ComebackTracking);

public interface IGymDashboardRepository
{
    /// <summary>
    /// Counts for one gym: active members (deleted users left out), accepted check-ins on <paramref name="today"/>, bookings holding a place in
    /// non-cancelled sessions starting in [<paramref name="dayStartUtc"/>, <paramref name="dayEndUtc"/>) and report
    /// cases that are Open or InReview. With <paramref name="includeComeback"/>: approved comeback cases that are Returned,
    /// and those still Approved, Sent or Tracking; 0 without it.
    /// </summary>
    Task<GymDashboardCounts> GetCountsAsync(
        Guid workspaceId, DateOnly today, DateTimeOffset dayStartUtc, DateTimeOffset dayEndUtc, bool includeComeback,
        CancellationToken cancellationToken = default);
}

/// <summary>The counts of the staff shortcuts; a count is null when it was not asked for.</summary>
public sealed record StaffShortcutCounts(int? PendingBookings, int? OpenReservations, int? TodaysCheckIns, int? PendingJoinRequests);

/// <summary>Which shortcut counts to read (one flag per permission the caller holds).</summary>
public sealed record StaffShortcutWanted(bool Bookings, bool Reservations, bool CheckIns, bool JoinRequests);

public interface IStaffShortcutsRepository
{
    /// <summary>
    /// Counts for one gym: Requested bookings of Scheduled sessions that have not started, Reserved shop reservations (the
    /// staff queue's open ones), accepted check-ins on <paramref name="today"/> and Pending join requests.
    /// Only the wanted counts are read.
    /// </summary>
    Task<StaffShortcutCounts> GetCountsAsync(
        Guid workspaceId, StaffShortcutWanted wanted, DateOnly today, DateTimeOffset now, CancellationToken cancellationToken = default);
}
