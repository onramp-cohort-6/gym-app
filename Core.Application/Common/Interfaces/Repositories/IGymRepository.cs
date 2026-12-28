using Core.Domain.Ai;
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

    /// <summary>
    /// Finds what a typed code joins, across ALL gyms: a gym's join code, or a member's personal invite code (the longer
    /// one), which also names the referrer. A member code works only while that member is active in the gym and their
    /// account is active. Null for any other code. Whether the gym can take members is the caller's check.
    /// </summary>
    Task<JoinTarget?> FindJoinTargetAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>True when any gym already uses this join code (across all gyms; used to pick a free code).</summary>
    Task<bool> JoinCodeExistsAsync(string joinCode, CancellationToken cancellationToken = default);

    /// <summary>Tracked settings of one gym, or null. Subject to the tenancy filter: only the session gym is visible.</summary>
    Task<GymSettings?> GetSettingsAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The policy switches of one gym (read-only), or null when the gym has no row, which means every switch is off.
    /// Subject to the tenancy filter: only the session gym is visible.
    /// </summary>
    Task<GymPolicies?> GetPoliciesAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The notification switches of the active members of one gym among the given users (a member with no profile row has both on).
    /// Takes the gym explicitly, because notifications are also sent by jobs; users who are not active members are left out, unless
    /// <paramref name="includeInactive"/> is set: then anyone with a membership row in that gym (pending, rejected, left) is included.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, MemberNotificationSwitches>> GetNotificationSwitchesAsync(
        Guid workspaceId, IReadOnlyCollection<Guid> userIds, bool includeInactive = false, CancellationToken cancellationToken = default);

    void Add(GymSettings settings);

    void Add(MemberProfile profile);

    void Add(PointRule rule);

    void Add(KnowledgeDocument document);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>The gym a typed code leads to. <see cref="ReferrerUserId"/> is set for a member's invite code.</summary>
public sealed record JoinTarget(GymSettings Settings, Guid? ReferrerUserId);

/// <summary>One member's notification switches in one gym.</summary>
public sealed record MemberNotificationSwitches(bool PushEnabled, bool InAppEnabled);
