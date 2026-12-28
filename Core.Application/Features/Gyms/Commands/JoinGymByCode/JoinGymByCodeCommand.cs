using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.JoinGymByCode;

/// <summary>
/// The signed-in caller joins a gym with its join code or a member's invite code (<c>POST /gyms/join</c>). Returns the gym (workspace) id and the
/// membership status: Pending while <c>GymSettings.JoinRequiresApproval</c> is on, else Active. A wrong, unknown or
/// inactive code, and a gym that cannot take members, all answer the same 404 <c>Gym.InvalidJoinCode</c>, so the endpoint
/// cannot be used to find out which codes exist.
/// </summary>
public sealed record JoinGymByCodeCommand(string Code) : ICommand<JoinGymResult>;
