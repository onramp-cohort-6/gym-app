using Core.Application.Common.Cqrs;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetCheckInQr;

/// <summary>
/// The current check-in QR token of the session gym, for the screen at the door (<c>GET /gyms/mine/check-in-qr</c>).
/// The caller needs <c>checkin.manage</c> (checked on the route). A gym with no settings row is 404 <c>Gym.SettingsNotFound</c>.
/// </summary>
public sealed record GetCheckInQrQuery : IQuery<CheckInQrDto>;
