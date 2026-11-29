using Core.Application.Common.Features;
using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.CreateWorkspace;

/// <summary>
/// Self-service workspace creation — any authenticated user can spin up a brand-new, standalone
/// workspace (workspaces are flat; there is no parent/child tree) and becomes its sole member
/// with the Admin role, the same shape <c>RegisterCommand</c> gives every new account. This is
/// deliberately NOT gated by a permission policy — creating a workspace is an unprivileged
/// action every user can take.
/// </summary>
[RequiresFeature(FeatureRegistry.Keys.WorkspaceCreation)]
public sealed record CreateWorkspaceCommand(string Name) : ICommand<CreateWorkspaceResponse>;

public sealed record CreateWorkspaceResponse(Guid WorkspaceId, string WorkspaceName, Guid RoleId, string RoleName);
