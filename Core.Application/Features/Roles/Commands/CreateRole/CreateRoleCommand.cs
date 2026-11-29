using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Roles.Commands.CreateRole;

[RequiresFeature(FeatureRegistry.Keys.Roles)]
public sealed record CreateRoleCommand(
    string Name,
    string? Description,
    int Level,
    Guid? WorkspaceId,
    List<string> PermissionNames) : ICommand<Guid>;
