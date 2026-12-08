using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Gyms.Commands.RegenerateJoinCode;

/// <summary>The join code of a gym and whether it currently accepts new members.</summary>
public sealed record JoinCodeDto(string JoinCode, bool JoinCodeActive);

/// <summary>
/// Gives the caller's session gym a new join code (<c>POST /gyms/mine/join-code/regenerate</c>); the old code stops working at once.
/// Creates the gym settings row on first use. Platform admin or an Admin-level member. The gym must have a time zone:
/// a gym without <c>Workspace.TimeZone</c> is refused (422 <c>Gym.TimeZoneRequired</c>), because daily rules need it.
/// </summary>
public sealed record RegenerateJoinCodeCommand : ICommand<JoinCodeDto>;
