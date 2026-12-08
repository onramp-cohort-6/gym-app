using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Gyms.Commands.JoinGymByCode;

/// <summary>
/// The signed-in caller joins a gym with its join code (<c>POST /gyms/join</c>). Returns the gym (workspace) id.
/// A wrong, unknown or inactive code, and a gym that cannot take members, all answer the same 404
/// <c>Gym.InvalidJoinCode</c>, so the endpoint cannot be used to find out which codes exist.
/// </summary>
public sealed record JoinGymByCodeCommand(string Code) : ICommand<Guid>;
