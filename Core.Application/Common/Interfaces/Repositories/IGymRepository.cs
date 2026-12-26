using Core.Domain.Gyms;
using Core.Domain.Points;

namespace Core.Application.Common.Interfaces.Repositories;

public interface IGymRepository
{
    /// <summary>
    /// Finds a gym by its join code across ALL gyms (read-only). The joining person is not a member yet, so the tenancy
    /// filter is deliberately bypassed for this one lookup, with a logged reason.
    /// </summary>
    Task<GymSettings?> GetByJoinCodeAsync(string joinCode, CancellationToken cancellationToken = default);

    /// <summary>True when any gym already uses this join code (across all gyms; used to pick a free code).</summary>
    Task<bool> JoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken = default);

    /// <summary>Tracked settings of one gym, or null. Subject to the tenancy filter: only the session gym is visible.</summary>
    Task<GymSettings?> GetSettingsAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The policy switches of one gym (read-only), or null when the gym has no row, which means every switch is off.
    /// Subject to the tenancy filter: only the session gym is visible.
    /// </summary>
    Task<GymPolicies?> GetPoliciesAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    void Add(GymSettings settings);

    void Add(MemberProfile profile);

    void Add(PointRule rule);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
