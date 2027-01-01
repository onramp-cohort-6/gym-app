using Core.Application.Common.Cqrs;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Application.Features.CheckIn.Queries.GetJoinCode;

/// <summary>
/// The session gym's join code and whether it is active (<c>GET /gyms/mine/join-code</c>). The caller needs
/// <c>checkin.manage</c> (checked on the route). A gym with no settings row is 404 <c>Gym.SettingsNotFound</c>.
/// </summary>
public sealed record GetJoinCodeQuery : IQuery<JoinCodeDto>;
