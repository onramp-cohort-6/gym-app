using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Workspaces.Commands.InviteWorkspaceMember;

/// <summary>
/// "As a normal user, invite people who don't have an account yet" — the counterpart to
/// <c>AddWorkspaceMemberCommand</c>, which only works for an email that already has an account.
/// If <see cref="Email"/> already belongs to a real account, this behaves exactly like
/// <c>AddWorkspaceMemberCommand</c> (added immediately, no email round-trip); only a genuinely
/// new email gets a pending <c>WorkspaceInvite</c> + an emailed accept link. Same authorization
/// as <c>AddWorkspaceMemberCommand</c>: SuperAdmin, or an Admin-level active member of the
/// workspace.
/// </summary>
[RequiresCapability(Capability.Invites)]
[RequiresFeature(FeatureRegistry.Keys.InviteByEmail)]
public sealed record InviteWorkspaceMemberCommand(Guid WorkspaceId, string Email, Guid RoleId) : ICommand<InviteWorkspaceMemberResponse>;

public sealed record InviteWorkspaceMemberResponse(
    bool WasExistingAccount,
    Guid? UserId,
    string Email,
    Guid RoleId,
    string RoleName);
