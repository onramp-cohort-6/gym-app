using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking.Commands.CreateSession;

public sealed class CreateSessionCommandHandler(
    ICallerContextService callerContextService,
    IGymServiceRepository services,
    ISessionRepository sessions,
    ICoachRepository coaches,
    IGymTimeZoneProvider timeZones,
    IActivityLogService activityLogService) : IRequestHandler<CreateSessionCommand, Result<SessionsCreatedDto>>
{
    public async Task<Result<SessionsCreatedDto>> Handle(CreateSessionCommand command, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<SessionsCreatedDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;
        var request = command.Request;

        var service = await services.GetAsync(request.ServiceId, cancellationToken);
        if (service is null || !service.IsActive)
            return Result<SessionsCreatedDto>.Failure(ServiceErrors.NotFound);

        var zone = await timeZones.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zone.IsSuccess)
            return Result<SessionsCreatedDto>.Failure(zone.Error);

        // The first week is strict (a time that does not exist is refused); later weeks of a series never fail on that.
        var firstStart = GymTime.ToUtc(request.LocalDate, request.StartTime, zone.Value!);
        if (!firstStart.IsSuccess)
            return Result<SessionsCreatedDto>.Failure(firstStart.Error);

        var dates = new List<DateOnly> { request.LocalDate };
        if (request.RepeatUntil is { } until)
        {
            for (var week = 1; week < SessionRules.SeriesWeeks && request.LocalDate.AddDays(7 * week) <= until; week++)
                dates.Add(request.LocalDate.AddDays(7 * week));
        }

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var now = DateTimeOffset.UtcNow;
        var capacity = request.Capacity ?? service.DefaultCapacity;

        var created = await sessions.RunExclusiveAsync(caller.WorkspaceId, request.CoachUserId, request.SpaceId, [], async () =>
        {
            SessionSeries? series = null;
            if (request.RepeatUntil is { } repeatUntil)
            {
                series = new SessionSeries
                {
                    Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, ServiceId = service.Id, CoachUserId = request.CoachUserId,
                    SpaceId = request.SpaceId, DayOfWeek = request.LocalDate.DayOfWeek, StartTime = request.StartTime,
                    RepeatUntil = repeatUntil, Capacity = request.Capacity, GeneratedThrough = dates[^1],
                };
                sessions.Add(series);
            }

            var made = new List<Session>();
            foreach (var date in dates)
            {
                var startsAt = date == request.LocalDate ? firstStart.Value : GymTime.ToUtcLenient(date, request.StartTime, zone.Value!);
                var endsAt = startsAt + duration;
                var check = await SessionRules.CheckAsync(
                    caller.WorkspaceId, service.RequiresCoach, request.CoachUserId, request.SpaceId, startsAt, endsAt,
                    zone.Value!, now, null, coaches, sessions, cancellationToken);
                if (!check.IsSuccess)
                    return Result<List<Session>>.Failure(check.Error);

                var session = new Session
                {
                    Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId, ServiceId = service.Id, CoachUserId = request.CoachUserId,
                    SpaceId = request.SpaceId, SeriesId = series?.Id, StartsAt = startsAt, EndsAt = endsAt, Capacity = capacity,
                };
                sessions.Add(session);
                made.Add(session);
                // The next week must see this one when it checks the coach and the space.
                await sessions.SaveChangesAsync(cancellationToken);
            }

            return Result<List<Session>>.Success(made);
        }, cancellationToken);
        if (!created.IsSuccess)
            return Result<SessionsCreatedDto>.Failure(created.Error);

        MemberRef? coach = null;
        if (request.CoachUserId is { } coachId)
            (await SessionRules.CoachRefsAsync(caller.WorkspaceId, coaches, cancellationToken)).TryGetValue(coachId, out coach);
        var spaceName = request.SpaceId is { } spaceId ? (await sessions.GetSpaceAsync(spaceId, cancellationToken))?.Name : null;
        var dtos = created.Value!.Select(s => SessionRules.ToDto(s, zone.Value!, coach, spaceName, 0)).ToList();

        var first = created.Value![0];
        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "Session", first.SeriesId ?? first.Id,
            first.SeriesId is null ? "Created" : "SeriesCreated", cancellationToken: cancellationToken);

        return Result<SessionsCreatedDto>.Success(new SessionsCreatedDto(
            first.SeriesId is null ? first.Id : null, first.SeriesId, dtos));
    }
}
