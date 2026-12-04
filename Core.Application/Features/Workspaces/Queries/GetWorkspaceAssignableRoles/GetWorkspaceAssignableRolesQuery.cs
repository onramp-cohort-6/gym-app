using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceAssignableRoles;

/// <summary>
/// Roles a workspace Admin can assign to a member *of that workspace* — every non-SuperAdmin
/// role visible to it (global roles, plus any scoped specifically to it), Admin included. This
/// is deliberately a different (looser) set than <c>GetAssignableRolesQuery</c>, which is the
/// hierarchical "roles strictly below my own level" rule for the old workspace-management screens —
/// a workspace's own Admin promoting a peer to Admin within that same workspace is a normal,
/// expected action here, not a privilege escalation.
/// </summary>
public sealed record GetWorkspaceAssignableRolesQuery(Guid WorkspaceId, int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IQuery<PagedResponse<WorkspaceRoleResponse>>;

public sealed record WorkspaceRoleResponse(Guid Id, string Name, int Level);
