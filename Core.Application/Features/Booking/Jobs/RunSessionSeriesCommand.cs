using MediatR;
using Core.Application.Common;
using Core.Application.Common.Cqrs;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.Jobs;

namespace Core.Application.Features.Booking.Jobs;

/// <summary>Body of the tracked <c>SessionSeriesExtend</c> job (daily): keeps four weeks of every weekly series. Returns how many sessions it made.</summary>
public sealed record RunSessionSeriesCommand : ICommand<int>;

public sealed class RunSessionSeriesCommandHandler(
    BookingJobGyms gyms,
    IBookingJobRepository jobs,
    ISessionRepository sessions,
    IGymServiceRepository services,
    ICoachRepository coaches) : IRequestHandler<RunSessionSeriesCommand, Result<int>>
{
    private const string Source = "SessionSeriesExtend";

    public async Task<Result<int>> Handle(RunSessionSeriesCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var made = 0;
        // Yesterday (UTC) so no gym that is still on the previous date is missed; each gym then uses its own date.
        var gymIds = await jobs.ListGymsWithSeriesAsync(DateOnly.FromDateTime(now.UtcDateTime).AddDays(-1), cancellationToken);
        await gyms.ForEachAsync(gymIds, Source, async (gymId, zone) =>
        {
            foreach (var series in await jobs.ListLiveSeriesAsync(GymTime.Today(now, zone), cancellationToken))
                made += await ExtendAsync(gymId, series, zone, now, cancellationToken);
        }, cancellationToken);

        gyms.Log.Log(JobLogLevel.Information, $"Created {made} session(s).", new { created = made }, source: Source);
        return Result<int>.Success(made);
    }

    private async Task<int> ExtendAsync(Guid gymId, SessionSeries listed, TimeZoneInfo zone, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var service = await services.GetAsync(listed.ServiceId, cancellationToken);
        if (service is null || !service.IsActive)
            return 0;

        var result = await sessions.RunExclusiveAsync(gymId, listed.CoachUserId, listed.SpaceId, [], async () =>
        {
            // Staff may cancel the series while the job runs: the row is locked and read again.
            await sessions.LockSeriesAsync(listed.Id, cancellationToken);
            var series = await sessions.GetSeriesAsync(listed.Id, cancellationToken);
            if (series is null || series.CancelledAt is not null)
                return Result<int>.Success(0);

            var today = GymTime.Today(now, zone);
            var last = series.GeneratedThrough
                       ?? (await jobs.GetLastStartOfSeriesAsync(series.Id, cancellationToken) is { } start ? GymTime.ToLocal(start, zone).Date : (DateOnly?)null)
                       ?? today.AddDays(-1);
            var horizon = today.AddDays(7 * SessionRules.SeriesWeeks - 1);
            if (series.RepeatUntil < horizon)
                horizon = series.RepeatUntil;

            var from = last >= today ? last.AddDays(1) : today;
            var date = from.AddDays(((int)series.DayOfWeek - (int)from.DayOfWeek + 7) % 7);
            var count = 0;
            for (; date <= horizon; date = date.AddDays(7))
            {
                var startsAt = GymTime.ToUtcLenient(date, series.StartTime, zone);
                var endsAt = startsAt + TimeSpan.FromMinutes(service.DurationMinutes);
                var check = await SessionRules.CheckAsync(
                    gymId, service.RequiresCoach, series.CoachUserId, series.SpaceId, startsAt, endsAt, zone, now, null,
                    coaches, sessions, cancellationToken);
                // A week that fails a rule (coach gone or away, space full) is left out for good: staff can add it by hand.
                series.GeneratedThrough = date;
                if (!check.IsSuccess)
                {
                    gyms.Log.Log(JobLogLevel.Warning, $"Series {series.Id}: no session on {date:yyyy-MM-dd} ({check.Error.Code}).",
                        new { gymId, seriesId = series.Id }, source: Source);
                }
                else
                {
                    sessions.Add(new Session
                    {
                        Id = Guid.NewGuid(), WorkspaceId = gymId, ServiceId = service.Id, CoachUserId = series.CoachUserId,
                        SpaceId = series.SpaceId, SeriesId = series.Id, StartsAt = startsAt, EndsAt = endsAt,
                        Capacity = series.Capacity ?? service.DefaultCapacity,
                    });
                    count++;
                }

                await sessions.SaveChangesAsync(cancellationToken);
            }

            return Result<int>.Success(count);
        }, cancellationToken);

        return result.IsSuccess ? result.Value : 0;
    }
}
