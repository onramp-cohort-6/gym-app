using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Commands.CreateCheckIn;

/// <summary>
/// The caller checks in at their session gym (<c>POST /check-ins</c>) with the gym's QR token and, unless the location
/// is denied, their position. Checks run in this order: the QR token (422 <c>CheckIn.QrInvalid</c>), a check-in already
/// accepted on the gym-local day (409 <c>CheckIn.AlreadyToday</c>), then the location (422 <c>CheckIn.LocationDenied</c> when
/// no position was sent, 422 <c>CheckIn.TooFar</c> when outside the gym's radius). Every refused attempt is saved as a
/// <c>Refused</c> row with its reason. An accepted check-in is one per member, gym and gym-local day.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.GymCheckIn)]
public sealed record CreateCheckInCommand(string QrToken, decimal? Latitude, decimal? Longitude) : ICommand<CheckInResultDto>;
