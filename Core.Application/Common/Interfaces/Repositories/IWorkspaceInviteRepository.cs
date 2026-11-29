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

    void Add(WorkspaceInvite invite);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
