using Core.Application.Features.Gyms.Contracts;
using Core.Application.Common.Cqrs;
using Core.Domain.Identity;

namespace Core.Application.Features.Auth.Queries.GetMyWorkspaces;

public sealed record GetMyWorkspacesQuery : IQuery<IReadOnlyList<WorkspaceMembershipResponse>>;

/// <summary>Populates the workspace-switcher dropdown — every workspace the caller belongs to,
/// plus which one their current token is scoped to. <c>HasDashboardAccess</c> says whether
/// the person could open the staff dashboard there (platform admin, or a role with <c>dashboard.access</c> in a gym).</summary>
public sealed record WorkspaceMembershipResponse(
    Guid WorkspaceId,
    string WorkspaceName,
    Guid RoleId,
    string RoleName,
    int RoleLevel,
    bool IsCurrent,
    bool IsWorkspaceActive,
    WorkspaceKind Kind,
    GymMemberStatus MembershipStatus,
    string? DisplayName = null,
    string? LogoUrl = null,
    string? TimeZone = null,
    string? Currency = null,
    bool HasDashboardAccess = false);
