using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Gyms.Commands.UnblockPerson;

/// <summary>
/// Lifts a block of the session gym (<c>DELETE /gyms/mine/blocks/{userId}</c>, <c>checkin.manage</c>). Unblocking someone who
/// is not blocked changes nothing. A request the block rejected stays rejected.
/// </summary>
public sealed record UnblockPersonCommand(Guid UserId) : ICommand;
