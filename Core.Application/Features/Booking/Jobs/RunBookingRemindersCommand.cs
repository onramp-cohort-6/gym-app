using System.Globalization;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Domain.Bookings;
using Core.Domain.Jobs;
using Core.Domain.Notifications;

namespace Core.Application.Features.Booking.Jobs;

/// <summary>
/// Body of the tracked <c>BookingReminders</c> job (every 5 minutes): tells members with an approved booking about it
/// 24 hours and 1 hour before the start, once each. A moved session is announced again. Returns how many reminders went out.
/// </summary>
public sealed record RunBookingRemindersCommand : ICommand<int>;

public sealed class RunBookingRemindersCommandHandler(
    BookingJobGyms gyms,
    IBookingJobRepository jobs,
    IGymNotifier notifier,
    ILogger<RunBookingRemindersCommandHandler> logger) : IRequestHandler<RunBookingRemindersCommand, Result<int>>
{
    private const string Source = "BookingReminders";

    public async Task<Result<int>> Handle(RunBookingRemindersCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var sent = 0;
        var gymIds = await jobs.ListGymsWithSessionsAsync([BookingStatus.Approved], now, now.AddHours(24), cancellationToken);
        await gyms.ForEachAsync(gymIds, Source, async (gymId, zone) =>
        {
            // The one-hour notice goes first: someone booked that late gets it alone, not the day-before one too.
            sent += await RemindAsync(gymId, zone, true, now, cancellationToken);
            sent += await RemindAsync(gymId, zone, false, now, cancellationToken);
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Sent {sent} reminder(s).", new { sent }, source: Source);
        return Result<int>.Success(sent);
    }

    private async Task<int> RemindAsync(Guid gymId, TimeZoneInfo zone, bool oneHour, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var due = await jobs.ListDueRemindersAsync(oneHour, now, now.AddHours(oneHour ? 1 : 24), cancellationToken);
        var sent = 0;
        foreach (var session in due.GroupBy(d => (d.SessionId, d.StartsAt, d.ServiceName)))
        {
            var members = new List<Guid>();
            foreach (var booking in session)
            {
                var skip = !oneHour && booking.StartsAt <= now.AddHours(1);
                // Claimed before it is sent: a crash in between loses one reminder rather than sending it twice.
                if (await jobs.TryClaimReminderAsync(booking.BookingId, oneHour, booking.StartsAt, cancellationToken) && !skip)
                    members.Add(booking.MemberUserId);
            }

            if (members.Count == 0)
                continue;

            var local = GymTime.ToLocal(session.Key.StartsAt, zone);
            var when = string.Create(CultureInfo.InvariantCulture, $"{local.Date:d MMM} at {local.Time:HH:mm}");
            await notifier.TryAsync(new GymNotification(
                    gymId, members, NotificationType.Info, oneHour ? "Your session starts soon" : "Session reminder",
                    $"{session.Key.ServiceName} starts on {when}.", "Session", session.Key.SessionId),
                logger, $"Session {session.Key.SessionId} reminder", cancellationToken);
            sent += members.Count;
        }

        return sent;
    }
}
