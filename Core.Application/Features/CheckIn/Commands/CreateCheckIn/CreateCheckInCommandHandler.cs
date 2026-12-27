using System.Security.Cryptography;
using System.Text;
using MediatR;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.CheckIn.Contracts;
using DomainCheckIn = Core.Domain.CheckIns.CheckIn;
using DomainRefusal = Core.Domain.CheckIns.CheckInRefusalReason;
using DomainStatus = Core.Domain.CheckIns.CheckInStatus;
using DomainMethod = Core.Domain.CheckIns.CheckInMethod;

namespace Core.Application.Features.CheckIn.Commands.CreateCheckIn;

public sealed class CreateCheckInCommandHandler(
    ICallerContextService callerContextService,
    IGymRepository gymRepository,
    ICheckInRepository checkInRepository,
    IGymTimeZoneProvider gymTimeZoneProvider,
    IActivityLogService activityLogService) : IRequestHandler<CreateCheckInCommand, Result<CheckInResultDto>>
{
    /// <summary>Visits in a gym-local week that make the week count toward a streak (ER v4.2).</summary>
    public const int WeekTarget = 3;

    public async Task<Result<CheckInResultDto>> Handle(CreateCheckInCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CheckInResultDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        // A check-in is a person standing in the gym: never an API key or a support session.
        if (caller.IsApiKey || caller.IsSupportSession)
            return Result<CheckInResultDto>.Failure(Error.Forbidden("CheckIn.NotAllowed", "Only a member can check in."));

        var zoneResult = await gymTimeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zoneResult.IsSuccess)
            return Result<CheckInResultDto>.Failure(zoneResult.Error);
        var zone = zoneResult.Value!;

        var now = DateTimeOffset.UtcNow;
        var localDate = GymTime.Today(now, zone);

        // The token is looked up in the caller's own gym only (tenancy filter), so another gym's QR is simply invalid.
        var settings = await gymRepository.GetSettingsAsync(caller.WorkspaceId, cancellationToken);
        if (settings is null || !TokenMatches(settings.CheckInQrToken, request.QrToken))
            return await RefuseAsync(caller, now, localDate, request, distance: null, DomainRefusal.QrInvalid,
                Error.Validation("CheckIn.QrInvalid", "This QR code is not valid for your gym."), cancellationToken);

        if (await checkInRepository.AcceptedExistsAsync(caller.UserId, localDate, cancellationToken))
            return await RefuseAsync(caller, now, localDate, request, distance: null, DomainRefusal.AlreadyToday,
                Error.Conflict("CheckIn.AlreadyToday", "You already checked in today."), cancellationToken);

        if (request.Latitude is null || request.Longitude is null)
            return await RefuseAsync(caller, now, localDate, request, distance: null, DomainRefusal.LocationDenied,
                Error.Validation("CheckIn.LocationDenied", "Allow location access to check in."), cancellationToken);

        // A gym without a position cannot be measured against: the check-in is refused as too far rather than
        // letting anyone in from anywhere (the gym settings page sets the position).
        int? distance = null;
        if (settings.Latitude is not null && settings.Longitude is not null)
            distance = GeoDistance.Meters((double)request.Latitude.Value, (double)request.Longitude.Value, (double)settings.Latitude.Value, (double)settings.Longitude.Value);

        if (distance is null || distance > settings.CheckInRadiusMeters)
            return await RefuseAsync(caller, now, localDate, request, distance, DomainRefusal.TooFar,
                Error.Validation("CheckIn.TooFar", "You are too far from the gym to check in."), cancellationToken);

        var checkIn = new DomainCheckIn
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            UserId = caller.UserId,
            CheckedInAt = now,
            LocalDate = localDate,
            Status = DomainStatus.Accepted,
            Method = DomainMethod.Qr,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            DistanceMeters = distance,
        };

        // Two parallel scans: the unique index lets exactly one through, the other is "already today".
        if (!await checkInRepository.TryAddAcceptedAsync(checkIn, cancellationToken))
            return await RefuseAsync(caller, now, localDate, request, distance, DomainRefusal.AlreadyToday,
                Error.Conflict("CheckIn.AlreadyToday", "You already checked in today."), cancellationToken);

        await activityLogService.LogAsync(
            userId: caller.UserId,
            workspaceId: caller.WorkspaceId,
            entityType: "CheckIn",
            entityId: checkIn.Id,
            action: "Accepted",
            metadata: null,
            cancellationToken: cancellationToken);

        var (weekStart, weekEnd) = GymTime.WeekRange(localDate);
        var weekVisits = await checkInRepository.CountAcceptedAsync(caller.UserId, weekStart, weekEnd, cancellationToken);

        // Points, streak and badges are paid by the points ledger (M4.5-B); until it exists a check-in earns none.
        return Result<CheckInResultDto>.Success(new CheckInResultDto(
            checkIn.Id, checkIn.CheckedInAt, checkIn.LocalDate, PointsEarned: 0, Breakdown: [], Balance: 0,
            weekVisits, WeekTarget, StreakWeeks: 0, NewBadges: []));
    }

    private async Task<Result<CheckInResultDto>> RefuseAsync(
        CallerContext caller, DateTimeOffset now, DateOnly localDate, CreateCheckInCommand request, int? distance,
        DomainRefusal reason, Error error, CancellationToken cancellationToken)
    {
        await checkInRepository.AddRefusedAsync(new DomainCheckIn
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            UserId = caller.UserId,
            CheckedInAt = now,
            LocalDate = localDate,
            Status = DomainStatus.Refused,
            RefusalReason = reason,
            Method = DomainMethod.Qr,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            DistanceMeters = distance,
        }, cancellationToken);

        return Result<CheckInResultDto>.Failure(error);
    }

    /// <summary>Constant-time compare, so the answer does not depend on how many leading characters were right.</summary>
    private static bool TokenMatches(string stored, string sent) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(stored), Encoding.UTF8.GetBytes(sent));
}
