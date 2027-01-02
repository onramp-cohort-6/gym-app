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

/// <summary>One partnership of the caller with the other person's name fields.</summary>
public sealed record PartnershipRow(
    Guid Id, Guid PartnerUserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl,
    PartnershipState Status, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, Guid ConversationId);

/// <summary>One request with the other person's name; <see cref="LastDeclinedAt"/>: the target's latest decline of the requester.</summary>
public sealed record PartnerRequestRow(
    Guid Id, Guid OtherUserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl, string? Message,
    DateTimeOffset? SuggestedTime, TrainTogetherStatus Status, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt,
    DateTimeOffset? LastDeclinedAt);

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

    /// <summary>
    /// Requests the caller sent (<paramref name="outgoing"/>) or received, newest first, after <paramref name="before"/>
    /// (created at, id). A request still open at <paramref name="now"/> is left out when the other person is no longer an active member.
    /// </summary>
    Task<List<PartnerRequestRow>> ListRequestsAsync(
        Guid workspaceId, Guid callerUserId, bool outgoing, DateTimeOffset now,
        (DateTimeOffset CreatedAt, Guid Id)? before, int take, CancellationToken cancellationToken = default);

    /// <summary>Saves; false when the open-pair unique index says the same request is already pending (a parallel send won).</summary>
    Task<bool> TrySaveRequestAsync(CancellationToken cancellationToken = default);

    /// <summary>A request of the session gym (read only), or null for an unknown or another gym's id.</summary>
    Task<TrainTogetherRequest?> GetRequestAsync(Guid requestId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves a request from Pending to <paramref name="status"/> in one conditional update, only while it has not expired.
    /// <c>RespondedAt</c> is set for Accepted and Declined (the decline wait counts from it). False when someone else answered first or it expired.
    /// </summary>
    Task<bool> TryAnswerAsync(Guid requestId, TrainTogetherStatus status, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Marks a request whose expiry passed as Expired (one conditional update, harmless when it was answered meanwhile).</summary>
    Task MarkExpiredAsync(Guid requestId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Accepts the request and creates the partnership, its direct chat and both participants in ONE transaction. Null when
    /// the request was answered or expired first, or the pair already trains together (nothing is saved then).
    /// </summary>
    Task<Partnership?> TryAcceptAsync(TrainTogetherRequest request, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>A partnership of the session gym (read only), or null for an unknown or another gym's id.</summary>
    Task<Partnership?> GetPartnershipAsync(Guid partnershipId, CancellationToken cancellationToken = default);

    /// <summary>My partnerships, Active first, then by start time (newest first).</summary>
    Task<List<PartnershipRow>> ListPartnershipsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends an Active partnership and makes its chat read-only in ONE transaction. False when it had already ended
    /// (a parallel end won); the history of the chat is untouched.
    /// </summary>
    Task<bool> TryEndAsync(Partnership partnership, Guid endedByUserId, DateTimeOffset now, CancellationToken cancellationToken = default);
}
