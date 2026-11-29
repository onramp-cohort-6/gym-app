using Core.Application.Common.Cqrs;
using Core.Application.Features.Auth.Queries.Login;

namespace Core.Application.Features.Auth.Commands.SwitchWorkspace;

/// <summary>
/// Phase 19 workspace switching (Notion/Postman-style). Verifies the caller holds an active
/// <c>WorkspaceMembership</c> in <see cref="WorkspaceId"/> via the existing refresh-token/cookie
/// session — same validation <c>RefreshCommandHandler</c> already does — then mints a fresh token
/// pair scoped to that workspace. No new session-store concept; this reuses the refresh-token
/// mechanism every other login path already uses.
/// </summary>
public sealed record SwitchWorkspaceCommand(Guid WorkspaceId, string? RefreshToken) : ICommand<AuthTokenResponse>;
