using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceInvites;

/// <summary>
/// The open (not yet accepted) invitations of a workspace, newest first, each marked <c>Pending</c> or
/// <c>Expired</c> so an admin can resend a lapsed one. Accepted invites are history, not "open", and are not listed.
/// Platform admin or an Admin-level member of the workspace (<c>WorkspaceAdminGuard</c>).
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.InviteByEmail)]
public sealed record GetWorkspaceInvitesQuery(Guid WorkspaceId) : IQuery<List<WorkspaceInviteSummaryResponse>>;

/// <summary>One open invitation. <c>Status</c> is <c>Pending</c> or <c>Expired</c>; the token itself is never exposed.</summary>
public sealed record WorkspaceInviteSummaryResponse(
    Guid Id,
    string Email,
    Guid RoleId,
    string RoleName,
    Guid InvitedByUserId,
    string? InvitedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastSentAt,
    DateTimeOffset ExpiresAt,
    string Status);
