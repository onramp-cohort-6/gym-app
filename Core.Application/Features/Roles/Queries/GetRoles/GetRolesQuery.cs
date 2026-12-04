using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Roles.Queries.GetRoles;

/// <summary>One page of the roles the caller may see (level, then name); <c>Search</c> matches the role name.</summary>
[RequiresFeature(FeatureRegistry.Keys.Roles)]
public sealed record GetRolesQuery(int Page = 1, int PageSize = PageRequest.DefaultPageSize, string? Search = null)
    : IQuery<PagedResponse<RoleResponse>>;

public sealed record RoleResponse(Guid Id, string Name, string? Description, int Level, Guid? WorkspaceId);
