using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;

/// <summary>
/// Public — accepting an invite either registers a brand-new account (deliberately no separate
/// "Personal" workspace this time; the invited workspace becomes their home, matching what
/// someone accepting a team invite actually expects) or, if an account with that email already
/// exists by the time they click through, just attaches the membership to it.
/// </summary>
public sealed record AcceptWorkspaceInviteCommand(
    string RawToken,
    string? FirstName,
    string? LastName,
    string? Password) : ICommand<Guid>;
