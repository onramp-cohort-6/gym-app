using Core.Domain.Identity;

namespace Core.Application.Common.Models;

/// <summary>One active session as the sessions list needs it (no token hash, no tracked entity).</summary>
public sealed record ActiveSessionRow(Guid SessionId, string? IpAddress, string? UserAgent, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

/// <summary>One of a user's workspace memberships (Active, or Pending when asked for) with only the columns the workspace switcher shows.</summary>
public sealed record MyWorkspaceRow(
    Guid WorkspaceId,
    string WorkspaceName,
    Guid RoleId,
    string RoleName,
    int RoleLevel,
    bool IsWorkspaceUsable,
    WorkspaceKind Kind,
    string? DisplayName,
    string? LogoUrl,
    string? TimeZone,
    string? Currency,
    MembershipStatus Status = MembershipStatus.Active);
