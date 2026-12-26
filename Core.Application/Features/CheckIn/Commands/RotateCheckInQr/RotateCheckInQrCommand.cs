using Core.Application.Common.Cqrs;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Commands.RotateCheckInQr;

/// <summary>
/// Gives the session gym a new check-in QR token (<c>POST /gyms/mine/check-in-qr/rotate</c>); the old token stops working
/// at once. The caller needs <c>checkin.manage</c> (checked on the route). A gym with no settings row is 404 <c>Gym.SettingsNotFound</c>.
/// </summary>
public sealed record RotateCheckInQrCommand : ICommand<CheckInQrDto>;
