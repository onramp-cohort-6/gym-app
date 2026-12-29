using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Gyms.Commands.BlockPerson;

/// <summary>
/// Blocks a person from asking to join or joining the session gym and rejects their waiting request
/// (<c>PUT /gyms/mine/blocks/{userId}</c>, <c>checkin.manage</c>). Repeating it changes nothing.
/// </summary>
public sealed record BlockPersonCommand(Guid UserId) : ICommand;
