using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Roles.Queries.GetRoles;

[RequiresFeature(FeatureRegistry.Keys.Roles)]
public sealed record GetRolesQuery() : IQuery<List<RoleResponse>>;

public sealed record RoleResponse(Guid Id, string Name, string? Description, int Level, Guid? WorkspaceId);
