using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Identity;

namespace Core.Infrastructure.Identity;

/// <inheritdoc cref="ISessionWorkspaceResolver"/>
public sealed class SessionWorkspaceResolver(
    IWorkspaceMembershipRepository workspaceMembershipRepository) : ISessionWorkspaceResolver
{
    public async Task<WorkspaceMembership?> ResolveAsync(
        User user,
        Guid? preferredWorkspaceId,
        CancellationToken cancellationToken = default)
    {
        // Active memberships in an active workspace — one query; the repo loads Workspace+Role.
        var usable = (await workspaceMembershipRepository.GetByUserIdAsync(user.Id, cancellationToken))
            .Where(m => m.Workspace.IsUsable)
            .ToList();

        return usable.FirstOrDefault(m => m.WorkspaceId == preferredWorkspaceId)
            ?? usable.FirstOrDefault(m => m.WorkspaceId == user.LastWorkspaceId)
            ?? usable.MinBy(m => m.JoinedAt);
    }
}
