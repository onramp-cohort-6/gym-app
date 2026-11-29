using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Roles.Commands.UpdateRole;

[RequiresFeature(FeatureRegistry.Keys.Roles)]
public sealed record UpdateRoleCommand(
    Guid RoleId,
    string Name,
    string? Description,
    int Level,
    Guid? WorkspaceId) : ICommand;
