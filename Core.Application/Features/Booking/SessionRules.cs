using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Bookings;
using DomainSessionStatus = Core.Domain.Bookings.SessionStatus;
using DomainBooking = Core.Domain.Bookings.Booking;
using DomainBookingStatus = Core.Domain.Bookings.BookingStatus;

namespace Core.Application.Features.Booking;

/// <summary>The checks a session must pass before it is stored (create and move), and the staff view of a stored one.</summary>
internal static class SessionRules
{
    /// <summary>Weekly series: how many weeks are created at once. A later job adds the rest.</summary>
    public const int SeriesWeeks = 4;

    public static Error NotFound => Error.NotFound("Session.NotFound", "Session not found.");

    public static Error SpaceNotFound => Error.NotFound("Space.NotFound", "Space not found.");

    /// <summary>Checks one session in order: not in the past, coach, coach hours, time off, coach busy, space. The caller holds the locks.</summary>
    public static async Task<Result> CheckAsync(
        Guid workspaceId, bool requiresCoach, Guid? coachUserId, Guid? spaceId, DateTimeOffset startsAt, DateTimeOffset endsAt,
        TimeZoneInfo zone, DateTimeOffset now, Guid? exceptSessionId, ICoachRepository coaches, ISessionRepository sessions,
        CancellationToken cancellationToken)
    {
        if (startsAt <= now)
            return Result.Failure(Error.Validation("Session.InPast", "A session cannot start in the past."));

        if (coachUserId is null && requiresCoach)
            return Result.Failure(Error.Validation("Session.CoachRequired", "This service needs a coach."));

        if (coachUserId is { } coach)
        {
            if (!await coaches.IsActiveCoachAsync(workspaceId, coach, cancellationToken))
                return Result.Failure(Error.NotFound("Member.NotFound", "Coach not found."));

            var status = CoachScheduleRule.Check(
                startsAt, endsAt, zone,
                await coaches.ListWeeklyAsync(coach, cancellationToken), await coaches.ListTimeOffAsync(coach, cancellationToken));
            if (status == CoachScheduleStatus.OutsideCoachHours)
                return Result.Failure(Error.Validation("Session.OutsideCoachHours", "The coach does not work at that time."));
            if (status == CoachScheduleStatus.CoachTimeOff)
                return Result.Failure(Error.Conflict("Session.CoachTimeOff", "The coach is away at that time."));
            if (await sessions.CoachIsBusyAsync(coach, startsAt, endsAt, exceptSessionId, cancellationToken))
                return Result.Failure(Error.Conflict("Session.CoachBusy", "The coach has another session at that time."));
        }

        if (spaceId is { } spaceKey)
        {
            var space = await sessions.GetSpaceAsync(spaceKey, cancellationToken);
            if (space is null || !space.IsActive)
                return Result.Failure(SpaceNotFound);
            if (await sessions.CountInSpaceAsync(spaceKey, startsAt, endsAt, exceptSessionId, cancellationToken) >= space.ConcurrentSessions)
                return Result.Failure(Error.Conflict("Session.SpaceBusy", "The space is full at that time."));
        }

        return Result.Success();
    }

    public static async Task<IReadOnlyDictionary<Guid, MemberRef>> CoachRefsAsync(
        Guid workspaceId, ICoachRepository coaches, CancellationToken cancellationToken)
        => (await coaches.ListCoachesAsync(workspaceId, cancellationToken)).ToDictionary(
            c => c.UserId, c => new MemberRef(c.UserId, CoachName(c.FirstName, c.LastName, c.Username), c.AvatarUrl));

    public static string CoachName(string? first, string? last, string? username)
    {
        var name = $"{first} {last}".Trim();
        return name.Length > 0 ? name : username ?? "Coach";
    }

    public static StaffSessionDto ToDto(Session s, TimeZoneInfo zone, MemberRef? coach, string? spaceName, int booked)
    {
        var local = GymTime.ToLocal(s.StartsAt, zone);
        return new StaffSessionDto(
            s.Id, s.StartsAt, s.EndsAt, local.Date, local.Time, coach, spaceName, s.Capacity, Math.Max(0, s.Capacity - booked),
            Enum.Parse<Contracts.SessionStatus>(s.Status.ToString()), null, null, s.ServiceId, s.SeriesId, booked);
    }

    /// <summary>The member view of a stored session: the staff fields without service, series and booked count, plus the caller's own booking.</summary>
    public static ServiceSessionDto ToMemberDto(MemberSessionRow m, TimeZoneInfo zone, MemberRef? coach)
    {
        var s = m.Row.Session;
        var local = GymTime.ToLocal(s.StartsAt, zone);
        return new ServiceSessionDto(
            s.Id, s.StartsAt, s.EndsAt, local.Date, local.Time, coach, m.Row.SpaceName, s.Capacity, Math.Max(0, s.Capacity - m.Row.Booked),
            Enum.Parse<Contracts.SessionStatus>(s.Status.ToString()), m.MyBookingId,
            m.MyBookingStatus is { } b ? Enum.Parse<Contracts.BookingStatus>(b.ToString()) : null);
    }

    /// <summary>Cancels the open bookings of these sessions and returns who had one (for the notice).</summary>
    public static async Task<List<DomainBooking>> CancelBookingsAsync(
        IEnumerable<Session> toCancel, Guid callerId, DateTimeOffset now, ISessionRepository sessions, CancellationToken cancellationToken)
    {
        var list = toCancel.ToList();
        foreach (var s in list)
            s.Status = DomainSessionStatus.Cancelled;
        var bookings = await sessions.ListOpenBookingsAsync(list.Select(s => s.Id).ToList(), cancellationToken);
        foreach (var b in bookings)
        {
            b.Status = DomainBookingStatus.Cancelled;
            b.DecidedByUserId = callerId;
            b.DecidedAt = now;
        }

        return bookings;
    }
}
