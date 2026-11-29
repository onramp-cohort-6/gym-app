using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Users.Commands.CreateUser;

[RequiresFeature(FeatureRegistry.Keys.Users)]
public sealed record CreateUserCommand(
    string? Email,
    string Password,
    string? FirstName,
    string? LastName,
    Guid RoleId,
    Guid? WorkspaceId,
    string? ProfilePicUrl = null,
    string? Username = null,
    string? EmailName = null) : ICommand<Guid>;   // EmailName: just the part before the @ — built only when the organisation has exactly one allowed domain
