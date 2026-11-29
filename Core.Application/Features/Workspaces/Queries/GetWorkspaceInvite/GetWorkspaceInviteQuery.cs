using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Queries.GetWorkspaceInvite;

/// <summary>Public — lets the accept-invite page render "You're invited to join X as Y" before
/// asking for a name/password. <see cref="RawToken"/> is the plaintext token from the link.</summary>
public sealed record GetWorkspaceInviteQuery(string RawToken) : IQuery<WorkspaceInvitePreviewResponse>;

public sealed record WorkspaceInvitePreviewResponse(string Email, string WorkspaceName, string RoleName);
