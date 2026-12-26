using Core.Application.Common.Paging;
using Core.Domain.Identity;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One member of a gym as staff see them, read from the membership, user, profile, points and check-ins.</summary>
public sealed record GymMemberRecord(
    Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl, string? MemberNumber, string RoleName,
    MembershipStatus Status, DateTimeOffset JoinedAt, int Points, int LifetimePoints, int LevelNumber, DateTimeOffset? LastVisitAt);

/// <summary>Read-only queries of the members of the session gym for the staff pages.</summary>
public interface IGymMemberQueryRepository
{
    /// <summary>
    /// One page of the gym's members, optionally filtered by name, username or member number (<paramref name="search"/>),
    /// membership <paramref name="status"/> and role name, ordered by name. Points are 0 and the level the first one for a
    /// member with no points row; the last visit is the newest accepted check-in.
    /// </summary>
    Task<(List<GymMemberRecord> Items, int TotalCount)> ListAsync(
        Guid workspaceId, string? search, MembershipStatus status, string? roleName, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>One member of the gym in any status, or null when the user has no membership there.</summary>
    Task<GymMemberRecord?> GetAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
}
