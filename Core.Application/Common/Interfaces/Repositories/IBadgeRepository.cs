using Core.Domain.Points;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>
/// What the badge checks read and write (M4.7-B). Every method names the gym and the member, so it works for a request (session gym) and
/// for a job (which sets the tenant scope to one gym first).
/// </summary>
public interface IBadgeRepository
{
    /// <summary>The eight global badges, in catalog order.</summary>
    Task<IReadOnlyList<Badge>> ListBadgesAsync(CancellationToken cancellationToken = default);

    /// <summary>When the member earned each badge in this gym, by badge id.</summary>
    Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetEarnedAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    Task<BadgeFacts> GetFactsAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Saves the badge. False when the member already has it in this gym (the unique index, so two checks at once award it once).</summary>
    Task<bool> TryAwardAsync(Guid workspaceId, Guid userId, Guid badgeId, DateTimeOffset awardedAt, CancellationToken cancellationToken = default);

    /// <summary>People with an active membership in the gym.</summary>
    Task<IReadOnlyList<Guid>> ListActiveMemberIdsAsync(Guid workspaceId, CancellationToken cancellationToken = default);
}
