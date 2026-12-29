using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.SendJoinRequest;

/// <summary>
/// Asks a listed gym to let the caller join (<c>POST /me/join-requests</c>). Always a Pending membership. A repeat
/// while one waits returns that one unchanged.
/// </summary>
public sealed record SendJoinRequestCommand(Guid GymId) : ICommand<MyJoinRequestDto>;
