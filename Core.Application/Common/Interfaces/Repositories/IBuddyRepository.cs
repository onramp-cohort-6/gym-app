using Core.Domain.Ai;
using Core.Domain.Gyms;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A member's profile in the gym with the hash of their stored vector (null when there is none).</summary>
public sealed record BuddyProfileRow(
    Guid UserId,
    string? FirstName,
    string? LastName,
    string? Username,
    string? AvatarUrl,
    string? Goals,
    ExperienceLevel? Level,
    string? PreferredTimes,
    string? VectorHash);

/// <summary>A current suggestion with the suggested member's profile.</summary>
public sealed record BuddySuggestionRow(
    Guid Id,
    Guid SuggestedUserId,
    string? FirstName,
    string? LastName,
    string? Username,
    string? AvatarUrl,
    string? Goals,
    ExperienceLevel? Level,
    string? PreferredTimes,
    string Explanation,
    string SharedFactors,
    BuddySuggestionStatus Status);

/// <summary>Buddy matching reads and writes for the session gym (the gym filter applies to every query).</summary>
public interface IBuddyRepository
{
    /// <summary>The caller as an ACTIVE member of the gym (profile fields are null when there is no profile row), or null.</summary>
    Task<BuddyProfileRow?> GetOwnProfileAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Active members who look for a partner, newest member first, up to <paramref name="take"/>, leaving out the caller, active partners,
    /// people with an open request in either direction, people who declined the caller after <paramref name="declinedAfter"/> and people
    /// the caller dismissed.
    /// </summary>
    Task<List<BuddyProfileRow>> ListCandidatesAsync(
        Guid workspaceId, Guid userId, DateTimeOffset now, DateTimeOffset declinedAfter, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// The caller's suggestions that are not dismissed or expired and whose person can still be asked (active, still looking for a partner,
    /// no active partnership, no open request, no decline after <paramref name="declinedAfter"/>), best first.
    /// </summary>
    Task<List<BuddySuggestionRow>> ListCurrentAsync(
        Guid workspaceId, Guid userId, DateTimeOffset now, DateTimeOffset declinedAfter, CancellationToken cancellationToken = default);

    /// <summary>Inserts or replaces the member's vector.</summary>
    Task UpsertVectorAsync(
        Guid workspaceId, Guid userId, float[] embedding, string profileHash, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Cosine similarity (1 = same) between the caller's vector and each given member's, for members that have one.</summary>
    Task<Dictionary<Guid, double>> GetSimilaritiesAsync(
        Guid workspaceId, Guid userId, IReadOnlyCollection<Guid> otherUserIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// In one transaction, deletes the caller's suggestions that are not dismissed and adds <paramref name="suggestions"/>.
    /// False when the pair index says a parallel run already added them (nothing is changed then).
    /// </summary>
    Task<bool> TryReplaceCurrentAsync(
        Guid workspaceId, Guid userId, IReadOnlyList<BuddySuggestion> suggestions, CancellationToken cancellationToken = default);

    /// <summary>Moves New suggestions to Viewed.</summary>
    Task MarkViewedAsync(IReadOnlyCollection<Guid> suggestionIds, CancellationToken cancellationToken = default);

    /// <summary>Dismisses the caller's own suggestion; false when there is no such suggestion (also another member's). Dismissing twice is fine.</summary>
    Task<bool> DismissAsync(Guid workspaceId, Guid userId, Guid suggestionId, CancellationToken cancellationToken = default);

    Task AddUsageAsync(AiUsageLog usage, CancellationToken cancellationToken = default);
}
