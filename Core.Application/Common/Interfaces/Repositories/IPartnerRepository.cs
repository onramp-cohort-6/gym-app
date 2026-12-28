using Core.Domain.Chat;
using Core.Domain.Gyms;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One member who is looking for a partner, as the search reads them. <see cref="JoinedAt"/> and <see cref="UserId"/> order and page the list.</summary>
public sealed record PartnerCandidateRow(
    Guid UserId,
    string? FirstName,
    string? LastName,
    string? Username,
    string? AvatarUrl,
    string? Goals,
    ExperienceLevel? ExperienceLevel,
    string? PreferredTimes,
    DateTimeOffset JoinedAt);

/// <summary>A member of the gym as a request target: <see cref="LookingForPartner"/> is their own switch.</summary>
public sealed record PartnerTargetRow(Guid UserId, bool LookingForPartner);

/// <summary>What the search needs to know about a request between the caller and a listed member.</summary>
public sealed record PartnerRequestLink(
    Guid RequesterUserId, Guid TargetUserId, TrainTogetherStatus Status, DateTimeOffset ExpiresAt, DateTimeOffset? RespondedAt);

/// <summary>Train-together reads and writes for the session gym (the gym filter applies to every query).</summary>
public interface IPartnerRepository
{
    /// <summary>
    /// Active members of the gym who are looking for a partner, other than <paramref name="callerUserId"/> and the people who are
    /// already their active partners, newest member first, after <paramref name="before"/> (joined at, user id).
    /// </summary>
    Task<List<PartnerCandidateRow>> ListCandidatesAsync(
        Guid workspaceId, Guid callerUserId, string? search, string? goal, ExperienceLevel? level,
        (DateTimeOffset JoinedAt, Guid UserId)? before, int take, CancellationToken cancellationToken = default);

    /// <summary>Open requests between the caller and these members (either direction) and the requests the caller sent that were declined.</summary>
    Task<List<PartnerRequestLink>> GetLinksAsync(Guid callerUserId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>The target as an ACTIVE member of the gym, or null.</summary>
    Task<PartnerTargetRow?> GetTargetAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    Task<bool> HasActivePartnershipAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default);

    /// <summary>Tracked Pending requests between the two people in either direction (an expired one is still listed).</summary>
    Task<List<TrainTogetherRequest>> GetPendingBetweenAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken = default);

    /// <summary>When the newest request <paramref name="requesterUserId"/> sent to <paramref name="targetUserId"/> was declined, or null.</summary>
    Task<DateTimeOffset?> GetLastDeclinedAtAsync(Guid requesterUserId, Guid targetUserId, CancellationToken cancellationToken = default);

    void Add(TrainTogetherRequest request);

    /// <summary>Saves; false when the open-pair unique index says the same request is already pending (a parallel send won).</summary>
    Task<bool> TrySaveRequestAsync(CancellationToken cancellationToken = default);
}
