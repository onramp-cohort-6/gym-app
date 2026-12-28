using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Notifications;
using Core.Domain.Bookings;
using Core.Domain.Jobs;
using Core.Domain.Notifications;

namespace Core.Application.Features.Booking.Jobs;

/// <summary>
/// Body of the tracked <c>BookingExpireRequests</c> job (every 10 minutes): a request staff did not answer before the session
/// started is Rejected with a note. Returns how many.
/// </summary>
public sealed record RunBookingExpiryCommand : ICommand<int>;

public sealed class RunBookingExpiryCommandHandler(
    BookingJobGyms gyms,
    IBookingJobRepository jobs,
    ISessionRepository sessions,
    IGymNotifier notifier,
    IActivityLogService activityLogService,
    ILogger<RunBookingExpiryCommandHandler> logger) : IRequestHandler<RunBookingExpiryCommand, Result<int>>
{
    private const string Source = "BookingExpireRequests";

    public const string Note = "Expired: the session started before staff answered.";

    /// <summary>At most this many per gym in one run, so a long history is closed over several runs and not all at once.</summary>
    public const int BatchSize = 500;

    public async Task<Result<int>> Handle(RunBookingExpiryCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var expired = 0;
        var gymIds = await jobs.ListGymsWithSessionsAsync([BookingStatus.Requested], DateTimeOffset.MinValue, now, cancellationToken);
        await gyms.ForEachAsync(gymIds, Source, async (gymId, _) =>
        {
            foreach (var due in await jobs.ListBookingsAsync(BookingStatus.Requested, DateTimeOffset.MinValue, now, BatchSize, cancellationToken))
            {
                if (!await RejectAsync(gymId, due, cancellationToken))
                    continue;

                expired++;
                // Old history is closed quietly.
                if (due.StartsAt > now.AddDays(-1))
                {
                    await notifier.TryAsync(new GymNotification(
                            gymId, [due.MemberUserId], NotificationType.Warning, "Booking not confirmed",
                            "Your request was not answered before the session started.", "Session", due.SessionId),
                        logger, $"Booking {due.BookingId} expiry", cancellationToken);
                }
            }
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Expired {expired} request(s).", new { expired }, source: Source);
        return Result<int>.Success(expired);
    }

    private async Task<bool> RejectAsync(Guid gymId, DueBooking due, CancellationToken cancellationToken)
    {
        var rejected = await sessions.RunExclusiveAsync(gymId, null, null, [due.SessionId], async () =>
        {
            var booking = await sessions.GetBookingAsync(due.BookingId, cancellationToken);
            if (booking is not { Status: BookingStatus.Requested })
                return Result<bool>.Success(false);

            booking.Status = BookingStatus.Rejected;
            booking.DecidedAt = DateTimeOffset.UtcNow;
            booking.Note = Note;
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }, cancellationToken);
        if (!rejected.IsSuccess || !rejected.Value)
            return false;

        await activityLogService.LogAsync(due.MemberUserId, gymId, "Booking", due.BookingId, "StatusChanged",
            JsonSerializer.Serialize(new { from = nameof(BookingStatus.Requested), to = nameof(BookingStatus.Rejected) }), cancellationToken);
        return true;
    }
}
