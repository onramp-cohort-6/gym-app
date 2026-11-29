using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Roles.Commands.AssignRolePermissions;

[RequiresFeature(FeatureRegistry.Keys.Roles)]
public sealed record AssignRolePermissionsCommand(
    Guid RoleId,
    List<string> PermissionNames) : ICommand;
