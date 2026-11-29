using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Auth.Commands.Register;

public sealed record RegisterCommand(
    string Email,
    string Password,
    string? FirstName,
    string? LastName,
    string? Username = null) : ICommand<Guid>;
