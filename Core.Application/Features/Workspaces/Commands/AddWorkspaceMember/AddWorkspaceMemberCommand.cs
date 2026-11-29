using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.AddWorkspaceMember;

/// <summary>
/// Minimal "add an existing account to a workspace" — enough to actually test the Phase 19
/// membership model with a second real user, without the full email-invite flow (pending
/// account creation, invite tokens) that Phase 20 will build. <see cref="Email"/> must already
/// belong to a real account; there is no invite-a-new-person path here yet.
/// </summary>
public sealed record AddWorkspaceMemberCommand(Guid WorkspaceId, string Email, Guid RoleId) : ICommand<AddWorkspaceMemberResponse>;

public sealed record AddWorkspaceMemberResponse(Guid UserId, string? UserEmail, Guid WorkspaceId, Guid RoleId, string RoleName);
