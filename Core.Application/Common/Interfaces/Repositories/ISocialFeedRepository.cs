using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One post of the feed with its author and the facts about its media.</summary>
public sealed record FeedPostRow(
    Guid Id, PostType Type, Guid AuthorUserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl,
    string? Caption, Guid MediaAssetId, string ObjectKey, string? ThumbnailKey, int Width, int Height, DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt, int LikeCount, int CommentCount, int ViewCount, bool LikedByMe, bool MediaReady);

/// <summary>One active story with its author; <c>Seen</c> is for the reader (their own stories count as seen).</summary>
public sealed record StoryRow(
    Guid Id, Guid AuthorUserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl,
    string? Caption, string ObjectKey, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, bool Seen);

/// <summary>Reads of the social feed in the session gym (the global tenancy filter applies).</summary>
public interface ISocialFeedRepository
{
    /// <summary>
    /// Published posts and reels whose media is Ready and belongs to the same gym, newest first by (CreatedAt, Id), after
    /// <paramref name="before"/>. Authors whose gym content is hidden are left out. <paramref name="reelsOnly"/> leaves out posts.
    /// </summary>
    Task<List<FeedPostRow>> ListFeedAsync(
        Guid userId, (DateTimeOffset CreatedAt, Guid Id)? before, int take, bool reelsOnly = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// One published, unexpired post of any type, not hidden with its author's content, whose media is Ready; the reader's own post
    /// also while its media is still being processed. Null for anything else.
    /// </summary>
    Task<FeedPostRow?> GetPostAsync(Guid postId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Published stories not expired at <paramref name="now"/> whose media is Ready and belongs to the same gym, oldest first. Authors
    /// whose gym content is hidden are left out.
    /// </summary>
    Task<List<StoryRow>> ListActiveStoriesAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default);
}
