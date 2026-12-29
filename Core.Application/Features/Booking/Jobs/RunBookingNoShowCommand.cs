using System.Text.Json;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.Jobs;

namespace Core.Application.Features.Booking.Jobs;

/// <summary>
/// Body of the tracked <c>BookingNoShow</c> job (hourly): once the gym-local day of a session is over, an Approved booking
/// becomes Attended when the member checked in that day, else NoShow. Returns how many became NoShow.
/// </summary>
public sealed record RunBookingNoShowCommand : ICommand<int>;

public sealed class RunBookingNoShowCommandHandler(
    BookingJobGyms gyms,
    IBookingJobRepository jobs,
    ISessionRepository sessions,
    IAttendanceMarker attendance,
    IFeatureGate featureGate,
    IActivityLogService activityLogService) : IRequestHandler<RunBookingNoShowCommand, Result<int>>
{
    private const string Source = "BookingNoShow";

    /// <summary>How far back the job looks, so its first run does not rewrite old history.</summary>
    public const int LookBackDays = 14;

    public async Task<Result<int>> Handle(RunBookingNoShowCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var from = now.AddDays(-LookBackDays);
        var missed = 0;
        var gymIds = await jobs.ListGymsWithSessionsAsync([BookingStatus.Approved], from, now, cancellationToken);
        await gyms.ForEachAsync(gymIds, Source, async (gymId, zone) =>
        {
            // Without check-ins there is nothing to judge attendance by: staff mark it by hand.
            if (!await featureGate.IsWorkspaceEnabledAsync(FeatureRegistry.Keys.GymCheckIn, gymId, cancellationToken))
                return;

            var today = GymTime.Today(now, zone);
            foreach (var booking in await jobs.ListBookingsAsync(BookingStatus.Approved, from, now, cancellationToken: cancellationToken))
            {
                var date = GymTime.ToLocal(booking.StartsAt, zone).Date;
                if (date >= today)
                    continue;

                if (await jobs.GetAcceptedCheckInAsync(booking.MemberUserId, date, cancellationToken) is { } checkIn)
                    await attendance.MarkAsync(gymId, booking.MemberUserId, checkIn, date, zone, cancellationToken);
                else if (await MarkNoShowAsync(gymId, booking, cancellationToken))
                    missed++;
            }
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Marked {missed} booking(s) as no-show.", new { noShow = missed }, source: Source);
        return Result<int>.Success(missed);
    }

    private async Task<bool> MarkNoShowAsync(Guid gymId, DueBooking due, CancellationToken cancellationToken)
    {
        var marked = await sessions.RunExclusiveAsync(gymId, null, null, [due.SessionId], async () =>
        {
            var booking = await sessions.GetBookingAsync(due.BookingId, cancellationToken);
            if (booking is not { Status: BookingStatus.Approved })
                return Result<bool>.Success(false);

            booking.Status = BookingStatus.NoShow;
            booking.DecidedAt = DateTimeOffset.UtcNow;
            // No staff user: that is what lets a later check-in correction turn it into Attended.
            booking.DecidedByUserId = null;
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }, cancellationToken);
        if (!marked.IsSuccess || !marked.Value)
            return false;

        await activityLogService.LogAsync(due.MemberUserId, gymId, "Booking", due.BookingId, "StatusChanged",
            JsonSerializer.Serialize(new { from = nameof(BookingStatus.Approved), to = nameof(BookingStatus.NoShow) }), cancellationToken);
        return true;
    }
}
