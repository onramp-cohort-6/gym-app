using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceMembers;

/// <summary>The member list behind a workspace — "as workspace admin, modify ... users",
/// "as super admin ... click it, see the list of users". SuperAdmin or an Admin-level active
/// member of the workspace.</summary>
public sealed record GetWorkspaceMembersQuery(Guid WorkspaceId) : IQuery<List<WorkspaceMemberResponse>>;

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
