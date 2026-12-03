using Core.Application.Common.Cqrs;
using Core.Application.Common.Features;
using Core.Application.Common.Policy;

namespace Core.Application.Features.Workspaces.Commands.ResendWorkspaceInvite;

/// <summary>
/// Sends an open invitation again: the old link stops working, a new token and a fresh 7-day expiry are issued and
/// the branded invite email goes out again. Works for an expired invite too. Same authorization as inviting
/// (platform admin or Admin-level member) and the same per-recipient cooldown (<c>Invites.TooSoon</c>).
/// </summary>
[RequiresCapability(Capability.Invites)]
[RequiresFeature(FeatureRegistry.Keys.InviteByEmail)]
public sealed record ResendWorkspaceInviteCommand(Guid WorkspaceId, Guid InviteId) : ICommand<ResendWorkspaceInviteResponse>;

public sealed record ResendWorkspaceInviteResponse(Guid Id, string Email, DateTimeOffset ExpiresAt);
