using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Notifications;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Notifications;

namespace Core.Application.Features.Booking.Commands.CancelSessionSeries;

public sealed class CancelSessionSeriesCommandHandler(
    ICallerContextService callerContextService,
    ISessionRepository sessions,
    IGymNotifier notifier,
    ILogger<CancelSessionSeriesCommandHandler> logger,
    IActivityLogService activityLogService) : IRequestHandler<CancelSessionSeriesCommand, Result<SeriesCancelledDto>>
{
    public async Task<Result<SeriesCancelledDto>> Handle(CancelSessionSeriesCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SeriesCancelledDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var series = await sessions.GetSeriesAsync(command.Id, cancellationToken);
        if (series is null)
            return Result<SeriesCancelledDto>.Failure(Error.NotFound("Series.NotFound", "Series not found."));

        var now = DateTimeOffset.UtcNow;
        // The rows of the future sessions are locked first (sorted), then everything is read again inside the lock.
        var ids = await sessions.ListFutureSessionIdsOfSeriesAsync(series.Id, now, cancellationToken);
        var done = await sessions.RunExclusiveAsync(caller.WorkspaceId, null, null, ids, async () =>
        {
            // Waits for the series job, so a session it is adding is cancelled too.
            await sessions.LockSeriesAsync(series.Id, cancellationToken);
            var tracked = await sessions.GetSeriesAsync(series.Id, cancellationToken);
            if (tracked is null)
                return Result<(int Count, List<Core.Domain.Bookings.Booking> Bookings)>.Failure(Error.NotFound("Series.NotFound", "Series not found."));
            tracked.CancelledAt ??= now;
            var future = await sessions.ListFutureOfSeriesAsync(series.Id, now, cancellationToken);
            var cancelledBookings = await SessionRules.CancelBookingsAsync(future, caller.UserId, now, sessions, cancellationToken);
            await sessions.SaveChangesAsync(cancellationToken);
            return Result<(int Count, List<Core.Domain.Bookings.Booking> Bookings)>.Success((future.Count, cancelledBookings));
        }, cancellationToken);
        if (!done.IsSuccess)
            return Result<SeriesCancelledDto>.Failure(done.Error);
        var bookings = done.Value.Bookings;

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "SessionSeries", series.Id, "Cancelled",
            cancellationToken: cancellationToken);

        // The notifier (M10.1-B) writes the in-app row and sends the push; call it after the save.
        var members = bookings.Select(b => b.MemberUserId).Distinct().ToList();
        if (command.Request.NotifyMembers && members.Count > 0)
        {
            await notifier.TryAsync(new GymNotification(
                caller.WorkspaceId, members, NotificationType.Warning, "Sessions cancelled",
                string.IsNullOrWhiteSpace(command.Request.Reason) ? "A weekly class was cancelled." : command.Request.Reason.Trim(),
                "SessionSeries", series.Id), logger, $"Series {series.Id} cancel", cancellationToken);
        }

        return Result<SeriesCancelledDto>.Success(new SeriesCancelledDto(series.Id, done.Value.Count));
    }
}
