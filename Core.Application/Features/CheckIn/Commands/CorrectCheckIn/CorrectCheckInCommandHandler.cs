using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Logging;
using Core.Application.Common;
using Core.Application.Common.GymTime;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking;
using Core.Application.Features.CheckIn.Contracts;
using Core.Domain.Identity;
using Core.Domain.Points;
using DomainCheckIn = Core.Domain.CheckIns.CheckIn;
using DomainMethod = Core.Domain.CheckIns.CheckInMethod;
using DomainStatus = Core.Domain.CheckIns.CheckInStatus;

namespace Core.Application.Features.CheckIn.Commands.CorrectCheckIn;

public sealed class CorrectCheckInCommandHandler(
    ICallerContextService callerContextService,
    IGymMemberQueryRepository memberRepository,
    ICheckInRepository checkInRepository,
    IGymTimeZoneProvider gymTimeZoneProvider,
    IPointsLedger pointsLedger,
    IAttendanceMarker attendanceMarker,
    IActivityLogService activityLogService,
    ILogger<CorrectCheckInCommandHandler> logger) : IRequestHandler<CorrectCheckInCommand, Result<CheckInCorrectionDto>>
{
    /// <summary>The time of day given to a correction for a past day, so its instant falls on that gym-local date.</summary>
    private static readonly TimeOnly PastDayTime = new(12, 0);

    public async Task<Result<CheckInCorrectionDto>> Handle(CorrectCheckInCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<CheckInCorrectionDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;

        var zoneResult = await gymTimeZoneProvider.GetAsync(caller.WorkspaceId, cancellationToken);
        if (!zoneResult.IsSuccess)
            return Result<CheckInCorrectionDto>.Failure(zoneResult.Error);
        var zone = zoneResult.Value!;

        var now = DateTimeOffset.UtcNow;
        var today = GymTime.Today(now, zone);
        if (request.LocalDate > today)
            return Result<CheckInCorrectionDto>.Failure(Error.Validation("CheckIn.DateInFuture", "A check-in cannot be entered for a day that has not come yet."));

        // Only an active member of this gym: another gym's person and a Pending, Left or Rejected one are the same 404.
        var member = await memberRepository.GetAsync(caller.WorkspaceId, request.UserId, cancellationToken);
        if (member is null || member.Status != MembershipStatus.Active)
            return Result<CheckInCorrectionDto>.Failure(Error.NotFound("Member.NotFound", "Member not found."));

        if (await checkInRepository.AcceptedExistsAsync(request.UserId, request.LocalDate, cancellationToken))
            return Result<CheckInCorrectionDto>.Failure(AlreadyThatDay);

        var reason = request.Reason.Trim();
        var checkIn = new DomainCheckIn
        {
            Id = Guid.NewGuid(),
            WorkspaceId = caller.WorkspaceId,
            UserId = request.UserId,
            CheckedInAt = request.LocalDate == today ? now : GymTime.ToUtcLenient(request.LocalDate, PastDayTime, zone),
            LocalDate = request.LocalDate,
            Status = DomainStatus.Accepted,
            Method = DomainMethod.StaffCorrection,
            CorrectedByUserId = caller.UserId,
            CorrectionReason = reason,
        };

        // The unique index lets exactly one accepted check-in through per member and day, also against a parallel scan.
        if (!await checkInRepository.TryAddAcceptedAsync(checkIn, cancellationToken))
            return Result<CheckInCorrectionDto>.Failure(AlreadyThatDay);

        await activityLogService.LogAsync(
            userId: caller.UserId, workspaceId: caller.WorkspaceId, entityType: "CheckIn", entityId: checkIn.Id, action: "Corrected",
            metadata: JsonSerializer.Serialize(new { memberUserId = request.UserId, localDate = request.LocalDate.ToString("yyyy-MM-dd"), reason }),
            cancellationToken: cancellationToken);

        // Like a scan: the check-in is saved, so a failure below never undoes it (and is logged). The weekly visit bonuses are not
        // paid for a correction. The member's last check-in date moves only for today, never back to a past day.
        var earned = await TryAwardAsync(caller, checkIn, reason, today, CancellationToken.None);
        try
        {
            await attendanceMarker.MarkAsync(caller.WorkspaceId, request.UserId, checkIn.Id, request.LocalDate, zone, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Attendance for corrected check-in {CheckInId} failed", checkIn.Id);
        }

        return Result<CheckInCorrectionDto>.Success(new CheckInCorrectionDto(checkIn.Id, checkIn.LocalDate, CheckInMethod.StaffCorrection, earned));
    }

    private static readonly Error AlreadyThatDay = Error.Conflict("CheckIn.AlreadyToday", "This member already has a check-in on that day.");

    private async Task<int> TryAwardAsync(CallerContext caller, DomainCheckIn checkIn, string reason, DateOnly today, CancellationToken cancellationToken)
    {
        try
        {
            var points = await pointsLedger.GetRulePointsAsync(caller.WorkspaceId, PointRuleCodes.CheckIn, cancellationToken);
            if (points is null)
                return 0;

            var paid = await pointsLedger.EarnAsync(new PointsEarnRequest(
                caller.WorkspaceId, checkIn.UserId, points.Value, PointReason.Rule, $"checkin:{checkIn.Id}", checkIn.CheckedInAt, checkIn.LocalDate,
                RuleCode: PointRuleCodes.CheckIn, SourceType: "CheckIn", SourceId: checkIn.Id, Note: reason,
                AppliesDoubleWindow: true, LastCheckInDate: checkIn.LocalDate == today ? today : null), cancellationToken);
            if (paid.IsSuccess)
                return paid.Value!.Points;
            logger.LogWarning("Points for corrected check-in {CheckInId} refused: {Code}", checkIn.Id, paid.Error.Code);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Points for corrected check-in {CheckInId} failed", checkIn.Id);
        }

        return 0;
    }
}
