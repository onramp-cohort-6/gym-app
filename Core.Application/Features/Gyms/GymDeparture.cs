using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;

namespace Core.Application.Features.Gyms;

/// <summary>
/// What ending a membership does to the rest of the gym, shared by "staff remove a member" and "leave gym" (#198): the places the
/// person held in future sessions are freed, a coach with future sessions is refused, and the status change is saved in the same
/// transaction as the booking changes, or none of it is.
/// </summary>
internal static class GymDeparture
{
    private const string RetryCode = "Member.RemoveRetry";

    public static Error CoachHasFutureSessions { get; } = Error.Conflict(
        "Coach.HasFutureSessions", "This coach still has upcoming sessions. Change the coach or cancel the sessions first.");

    /// <summary>
    /// Ends the Active membership of <paramref name="userId"/> and returns the time it ended. Future bookings follow the move rules:
    /// Requested becomes Rejected, Approved and CancelRequested (and an Attended marked by an early check-in) become Cancelled; past bookings do not change. The session rows are
    /// locked first, in sorted order, like cancelling a series. A booking made while the locks were being taken is found after the
    /// status change and the whole transaction runs again with that session locked too.
    /// </summary>
    public static async Task<Result<DateTimeOffset>> EndAsync(
        Guid workspaceId, Guid userId, Guid actorUserId, bool hideContent,
        ISessionRepository sessions, IWorkspaceMembershipRepository memberships, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var now = DateTimeOffset.UtcNow;
            var locked = await sessions.ListFutureOpenBookingSessionIdsOfMemberAsync(userId, now, cancellationToken);
            var result = await sessions.RunExclusiveAsync(workspaceId, userId, null, locked, async () =>
            {
                if (await sessions.HasFutureSessionsAsCoachAsync(userId, now, cancellationToken))
                    return Result<DateTimeOffset>.Failure(CoachHasFutureSessions);

                var ended = await memberships.EndActiveMembershipAsync(workspaceId, userId, now, hideContent, byMember: actorUserId == userId, cancellationToken);
                if (ended == MembershipEndResult.NotActive)
                    return Result<DateTimeOffset>.Failure(Error.Conflict("Member.NotActive", "This person is not an active member of the gym."));
                if (ended == MembershipEndResult.LastAdmin)
                    return Result<DateTimeOffset>.Failure(Error.Conflict("Workspace.SoleAdmin", "This is the gym's only admin. Promote someone else first."));

                // A booking can have been saved after the locks were chosen: look again, now that the membership row is ours.
                var nowOpen = await sessions.ListFutureOpenBookingSessionIdsOfMemberAsync(userId, now, cancellationToken);
                if (nowOpen.Any(id => !locked.Contains(id)))
                    return Result<DateTimeOffset>.Failure(Error.Conflict(RetryCode, "A booking changed while the member was being removed."));

                foreach (var booking in await sessions.ListFutureOpenBookingsOfMemberAsync(userId, now, cancellationToken))
                {
                    booking.Status = booking.Status == BookingStatus.Requested ? BookingStatus.Rejected : BookingStatus.Cancelled;
                    booking.DecidedByUserId = actorUserId;
                    booking.DecidedAt = now;
                }

                await sessions.SaveChangesAsync(cancellationToken);
                return Result<DateTimeOffset>.Success(now);
            }, cancellationToken);

            if (result.IsSuccess || result.Error.Code != RetryCode)
                return result;
        }

        return Result<DateTimeOffset>.Failure(Error.Conflict("Member.RemoveBusy", "The member is changing bookings right now. Try again."));
    }
}
