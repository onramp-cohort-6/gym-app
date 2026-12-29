using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking;
using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.Points.Badges;
using Core.Domain.Points;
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
    IPointsLedger pointsLedger,
    IAttendanceMarker attendanceMarker,
    IBadgeAwarder badgeAwarder,
    IActivityLogService activityLogService,
    ILogger<CreateCheckInCommandHandler> logger) : IRequestHandler<CreateCheckInCommand, Result<CheckInResultDto>>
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

        // Points: the check-in rule, then the weekly visit bonus this visit reaches. The check-in is already saved and a
        // failure here never undoes it; each award has its own idempotency key, so paying twice is impossible. The awards and
        // the summary read do not use the request's token: a dropped connection after the save must not cost the member the
        // points (a second scan is refused as AlreadyToday and would not pay them later). A failed award is only logged, so a
        // repair job is needed for accepted check-ins without their "checkin:{id}" ledger row or their "visit:" bonus row
        // (planned with the points jobs, M4.10-B). The visit key holds the gym: points and weekly visits are per gym, so
        // a member of two gyms earns the bonus in each.
        var breakdown = new List<PointsLineDto>();
        await TryAwardAsync(caller, checkIn, PointRuleCodes.CheckIn, "Check-in", $"checkin:{checkIn.Id}", isFirst: true, breakdown, CancellationToken.None);
        if (VisitBonusRules.TryGetValue(weekVisits, out var bonusCode))
            await TryAwardAsync(caller, checkIn, bonusCode, $"{weekVisits} visits this week", $"visit:{caller.WorkspaceId}:{caller.UserId}:{weekStart:yyyyMMdd}:{weekVisits}", isFirst: false, breakdown, CancellationToken.None);
        var earned = breakdown.Sum(l => l.Points);

        var summary = await pointsLedger.GetSummaryAsync(caller.WorkspaceId, caller.UserId, CancellationToken.None);

        // Today's approved bookings become Attended. Like the points, a failure never undoes the check-in.
        try
        {
            await attendanceMarker.MarkAsync(caller.WorkspaceId, caller.UserId, checkIn.Id, localDate, zone, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Attendance for check-in {CheckInId} failed", checkIn.Id);
        }

        // Badges this check-in earned (First Step, and any other rule it completed). The awarder never throws and, like the points, does
        // not use the request's token. The badge job awards the ones that depend on weekly streaks or challenges.
        var newBadges = await badgeAwarder.CheckAsync(caller.WorkspaceId, caller.UserId, CancellationToken.None);

        return Result<CheckInResultDto>.Success(new CheckInResultDto(
            checkIn.Id, checkIn.CheckedInAt, checkIn.LocalDate, earned, breakdown, summary.Balance,
            weekVisits, WeekTarget, summary.StreakWeeks, newBadges));
    }

    /// <summary>The weekly visit bonuses by number of visits in the gym-local week (card #162: 4th and 5th, plus 6th and 7th that are seeded switched off). The 3rd visit pays nothing: it only makes the week count toward the streak.</summary>
    private static readonly IReadOnlyDictionary<int, string> VisitBonusRules = new Dictionary<int, string>
    {
        [4] = PointRuleCodes.Streak4, [5] = PointRuleCodes.Streak5,
        [6] = PointRuleCodes.Visit6, [7] = PointRuleCodes.Visit7,
    };

    private async Task TryAwardAsync(
        CallerContext caller, DomainCheckIn checkIn, string ruleCode, string label, string key, bool isFirst,
        List<PointsLineDto> breakdown, CancellationToken cancellationToken)
    {
        try
        {
            var points = await pointsLedger.GetRulePointsAsync(caller.WorkspaceId, ruleCode, cancellationToken);
            if (points is null)
                return;

            var paid = await pointsLedger.EarnAsync(new PointsEarnRequest(
                caller.WorkspaceId, caller.UserId, points.Value, PointReason.Rule, key, checkIn.CheckedInAt, checkIn.LocalDate,
                RuleCode: ruleCode, SourceType: "CheckIn", SourceId: checkIn.Id,
                AppliesDoubleWindow: isFirst, LastCheckInDate: isFirst ? checkIn.LocalDate : null), cancellationToken);
            if (paid.IsSuccess)
                breakdown.Add(new PointsLineDto(label, paid.Value!.Points));
            else
                logger.LogWarning("Points for check-in {CheckInId} rule {Rule} refused: {Code}", checkIn.Id, ruleCode, paid.Error.Code);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Points for check-in {CheckInId} rule {Rule} failed", checkIn.Id, ruleCode);
        }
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
