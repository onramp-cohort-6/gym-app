using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces;

/// <summary>
/// Resolves which workspace a session should be scoped to — the "login rule" shared by every
/// flow that issues or rotates a session (password login, MFA verification, token refresh):
///
/// 1. <paramref name="preferredWorkspaceId"/> when the user still holds an active membership
///    there and that workspace is active (refresh: the carried
///    <c>RefreshToken.CurrentWorkspaceId</c>, which keeps an explicit switch alive across
///    rotations);
/// 2. otherwise <c>User.LastWorkspaceId</c> under the same checks (the workspace the user last
///    explicitly chose);
/// 3. otherwise the user's oldest active membership in an active workspace.
///
/// Null when the user has no usable workspace at all — callers must reject the flow then
/// (login/MFA: 403; refresh: 401).
/// </summary>
public interface ISessionWorkspaceResolver
{
    Task<WorkspaceMembership?> ResolveAsync(
        User user,
        Guid? preferredWorkspaceId,
        CancellationToken cancellationToken = default);
}
