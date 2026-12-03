using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.DeleteWorkspaceLogo;

/// <summary>Removes the logo of the caller's session workspace (<c>DELETE /workspaces/mine/logo</c>);
/// succeeds when there is none. Platform admin or an Admin-level member.</summary>
public sealed record DeleteWorkspaceLogoCommand : ICommand;
