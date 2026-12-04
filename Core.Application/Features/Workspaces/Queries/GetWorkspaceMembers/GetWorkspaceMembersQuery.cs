using Core.Application.Common.Cqrs;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;

/// <summary>The member list behind a workspace — "as workspace admin, modify ... users",
/// "as super admin ... click it, see the list of users". SuperAdmin or an Admin-level active
/// member of the workspace.</summary>
public sealed record GetWorkspaceMembersQuery(Guid WorkspaceId, int Page = 1, int PageSize = PageRequest.DefaultPageSize, string? Search = null)
    : IQuery<PagedResponse<WorkspaceMemberResponse>>;

public sealed record WorkspaceMemberResponse(
    Guid UserId,
    string? Email,
    string? FirstName,
    string? LastName,
    Guid RoleId,
    string RoleName,
    int RoleLevel,
    bool IsActive,
    DateTimeOffset JoinedAt);
