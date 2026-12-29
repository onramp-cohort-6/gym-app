using Core.Domain.Gyms;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A badge a member earned.</summary>
public sealed record PublicBadgeRecord(string Code, string Name, string IconKey, DateTimeOffset AwardedAt);

/// <summary>What other members of the gym may see of a member: the public profile fields, the level and the badges.</summary>
public sealed record PublicMemberRecord(
    Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl, string? Bio, string? Goals,
    ExperienceLevel? ExperienceLevel, string? PreferredTimes, bool LookingForPartner, int LevelNumber,
    IReadOnlyList<PublicBadgeRecord> Badges);

/// <summary>
/// The per-gym member profile rows. Every call is subject to the tenancy filter: only the session gym is visible.
/// </summary>
public interface IMemberProfileRepository
{
    /// <summary>The profile of one membership (read-only), or null when the member has none yet.</summary>
    Task<MemberProfile?> GetAsync(Guid membershipId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The tracked profile of one membership, saving an empty one first when there is none. Safe when two requests
    /// create it at the same moment. Call it before changing anything else, because it saves.
    /// </summary>
    Task<MemberProfile> GetOrCreateAsync(Guid membershipId, Guid workspaceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the code only when the profile has none, and returns the code the profile holds afterwards, so two
    /// requests at the same moment both get the same one. Null when <paramref name="candidate"/> is already another
    /// member's code: try again with a new one. The profile row must exist.
    /// </summary>
    Task<string?> TrySetInviteCodeAsync(Guid membershipId, string candidate, CancellationToken cancellationToken = default);

    /// <summary>
    /// The public profile of an ACTIVE member of the session gym (the membership of that gym only), or null for anyone else.
    /// Date of birth, gender, member number, points balance and the notification switches are never read.
    /// </summary>
    Task<PublicMemberRecord?> GetPublicAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
}
