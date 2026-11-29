using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Permissions.Queries.GetPermissions;

[RequiresFeature(FeatureRegistry.Keys.Permissions)]
public sealed record GetPermissionsQuery() : IQuery<List<PermissionResponse>>;

public sealed record PermissionResponse(Guid Id, string Name, string? Description);
