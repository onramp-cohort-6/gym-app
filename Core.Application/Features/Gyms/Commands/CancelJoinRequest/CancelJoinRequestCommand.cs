using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Gyms.Commands.CancelJoinRequest;

/// <summary>Withdraws one of the caller's waiting joins (<c>DELETE /me/join-requests/{id}</c>). The row stays as history.</summary>
public sealed record CancelJoinRequestCommand(Guid Id) : ICommand;
