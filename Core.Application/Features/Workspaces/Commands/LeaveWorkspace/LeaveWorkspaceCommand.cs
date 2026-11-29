using Core.Application.Common.Cqrs;

namespace Core.Application.Features.Workspaces.Commands.LeaveWorkspace;

/// <summary>Leave a workspace you're a member of — "as admin, ... leave it", but available to
/// any member, not just admins. Refused if it's your only workspace (every user needs at least
/// one) or if you're its sole Admin while other members remain (promote someone first). If you
/// were its last member, the workspace is deleted along with your departure.</summary>
public sealed record LeaveWorkspaceCommand(Guid WorkspaceId) : ICommand;
