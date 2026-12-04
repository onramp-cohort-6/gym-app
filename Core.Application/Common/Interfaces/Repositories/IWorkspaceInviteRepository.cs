using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IWorkspaceInviteRepository
{
    /// <summary>Tracked, with Workspace and Role loaded — used both to preview an invite
    /// (<c>GetWorkspaceInviteQuery</c>) and to accept it (<c>AcceptWorkspaceInviteCommand</c>,
    /// which marks it accepted on the same tracked instance).</summary>
    Task<WorkspaceInvite?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>When the newest invite to this email in this workspace was created (any state), or null. Used for the configurable per-recipient invite cooldown.</summary>
    Task<DateTimeOffset?> GetLatestCreatedAtAsync(Guid workspaceId, string email, CancellationToken cancellationToken = default);

    /// <summary>Tracked, with Workspace and Role loaded, scoped to the workspace so an id from another workspace is simply not found. Used by resend and revoke.</summary>
    Task<WorkspaceInvite?> GetByIdAsync(Guid workspaceId, Guid inviteId, CancellationToken cancellationToken = default);

    /// <summary>Every not-yet-accepted invite of the workspace (expired ones included), newest first, with Role loaded, untracked.</summary>
    Task<(List<WorkspaceInvite> Items, int TotalCount)> ListOpenPagedByWorkspaceAsync(Guid workspaceId, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Spends the invite with one conditional UPDATE (<c>AcceptedAt</c> set only while still null): true for exactly one caller, so two parallel accepts of the same link cannot both go on to create the account or membership.</summary>
    Task<bool> TryClaimAsync(Guid inviteId, CancellationToken cancellationToken = default);

    /// <summary>Gives a claimed invite back (clears <c>AcceptedAt</c>) when the accept failed after the claim, so the link is not burned by a failed save.</summary>
    Task ReleaseClaimAsync(Guid inviteId, CancellationToken cancellationToken = default);

    void Remove(WorkspaceInvite invite);
    void Add(WorkspaceInvite invite);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
