using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Commands.CorrectCheckIn;

/// <summary>
/// Staff enter an accepted check-in for an active member on a gym-local date (<c>POST /check-ins/corrections</c>,
/// <c>checkin.manage</c>), with a reason of up to 200 characters. It has method <c>StaffCorrection</c>, pays the check-in rule
/// like a scan (the reason is the points note) and marks that day's approved bookings attended. A date after the gym's today is
/// 422 <c>CheckIn.DateInFuture</c>, a day the member already has an accepted check-in for is 409 <c>CheckIn.AlreadyToday</c>.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record CorrectCheckInCommand(Guid UserId, DateOnly LocalDate, string Reason) : ICommand<CheckInCorrectionDto>;
