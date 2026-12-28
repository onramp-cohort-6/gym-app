using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One post of the feed with its author and the facts about its media.</summary>
public sealed record FeedPostRow(
    Guid Id, PostType Type, Guid AuthorUserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl,
    string? Caption, Guid MediaAssetId, string ObjectKey, string? ThumbnailKey, int Width, int Height, DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt, int LikeCount, int CommentCount, int ViewCount, bool LikedByMe);

/// <summary>Reads of the social feed in the session gym (the global tenancy filter applies).</summary>
public interface ISocialFeedRepository
{
    /// <summary>
    /// Published posts and reels whose media is Ready and belongs to the same gym, newest first by (CreatedAt, Id), after
    /// <paramref name="before"/>. Authors whose gym content is hidden are left out.
    /// </summary>
    Task<List<FeedPostRow>> ListFeedAsync(
        Guid userId, (DateTimeOffset CreatedAt, Guid Id)? before, int take, CancellationToken cancellationToken = default);
}
