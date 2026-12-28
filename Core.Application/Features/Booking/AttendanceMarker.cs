using System.Text.Json;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking;

/// <summary>Attendance = the member's accepted check-in on the gym-local day of the session (ER v4.2, M3.8-B).</summary>
public interface IAttendanceMarker
{
    /// <summary>
    /// Marks the member's Approved bookings of the sessions on <paramref name="localDate"/> as Attended and links the check-in,
    /// also before a session starts. A NoShow that the system set (no staff user on it) becomes Attended too; a NoShow set by staff
    /// stays. CancelRequested is left for staff to decide. Returns how many bookings changed. A staff check-in correction for a past
    /// day calls this the same way.
    /// </summary>
    Task<int> MarkAsync(Guid workspaceId, Guid memberUserId, Guid checkInId, DateOnly localDate, TimeZoneInfo zone, CancellationToken cancellationToken = default);
}

public sealed class AttendanceMarker(ISessionRepository sessions, IActivityLogService activityLogService) : IAttendanceMarker
{
    public async Task<int> MarkAsync(
        Guid workspaceId, Guid memberUserId, Guid checkInId, DateOnly localDate, TimeZoneInfo zone, CancellationToken cancellationToken = default)
    {
        var (from, to) = GymTime.LocalDayRangeUtc(localDate, zone);
        var sessionIds = await sessions.ListAttendanceSessionIdsAsync(memberUserId, from, to, cancellationToken);
        if (sessionIds.Count == 0)
            return 0;

        // The session rows are locked first, like every change to a booking's status.
        var marked = await sessions.RunExclusiveAsync(workspaceId, null, null, sessionIds, async () =>
        {
            var changed = new List<(Guid Id, BookingStatus From)>();
            var now = DateTimeOffset.UtcNow;
            foreach (var booking in await sessions.ListAttendanceBookingsAsync(memberUserId, sessionIds, cancellationToken))
            {
                changed.Add((booking.Id, booking.Status));
                booking.Status = BookingStatus.Attended;
                booking.CheckInId = checkInId;
                booking.DecidedAt = now;
            }

            await sessions.SaveChangesAsync(cancellationToken);
            return Result<List<(Guid Id, BookingStatus From)>>.Success(changed);
        }, cancellationToken);
        if (!marked.IsSuccess)
            return 0;

        foreach (var (id, previous) in marked.Value!)
        {
            await activityLogService.LogAsync(memberUserId, workspaceId, "Booking", id, "StatusChanged",
                JsonSerializer.Serialize(new { from = previous.ToString(), to = nameof(BookingStatus.Attended), checkInId }), cancellationToken);
        }

        return marked.Value!.Count;
    }
}
