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

    /// <summary>
    /// The people who can act in one gym on something needing <paramref name="permissionName"/>: Active, not switched off
    /// members of that gym whose role grants it, with a usable account and not blocked by the gym. Takes the gym
    /// explicitly, because the caller need not be in it (a person asking to join).
    /// </summary>
    Task<IReadOnlyList<Guid>> GetActiveMemberIdsWithPermissionAsync(Guid workspaceId, string permissionName, CancellationToken cancellationToken = default);

    /// <summary>The gym-wide opening hours of one gym (read-only). Subject to the tenancy filter: only the session gym is visible.</summary>
    Task<IReadOnlyList<GymOpeningHours>> GetOpeningHoursAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>The amenity codes one gym picked (read-only). Subject to the tenancy filter: only the session gym is visible.</summary>
    Task<IReadOnlyList<string>> GetAmenityCodesAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the listing columns of <paramref name="settings"/> (tracked or newly added) and replaces the gym's opening
    /// hours and amenities, all in one transaction and one save of a gym at a time, so two saves never mix.
    /// </summary>
    Task SaveListingAsync(GymSettings settings, IReadOnlyList<GymOpeningHours> hours, IReadOnlyList<GymAmenity> amenities,
        CancellationToken cancellationToken = default);

    void Add(GymSettings settings);

    void Add(MemberProfile profile);

    void Add(PointRule rule);

    void Add(KnowledgeDocument document);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves a new settings row; false (and the row is dropped from the context) when a parallel request created the gym's row first.</summary>
    Task<bool> TrySaveNewSettingsAsync(GymSettings settings, CancellationToken cancellationToken = default);
}

/// <summary>The gym a typed code leads to. <see cref="ReferrerUserId"/> is set for a member's invite code.</summary>
public sealed record JoinTarget(GymSettings Settings, Guid? ReferrerUserId);

/// <summary>One member's notification switches in one gym.</summary>
public sealed record MemberNotificationSwitches(bool PushEnabled, bool InAppEnabled);
