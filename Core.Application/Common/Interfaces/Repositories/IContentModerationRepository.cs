using Core.Application.Common.Paging;
using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>The facts about a post or comment that staff moderation needs.</summary>
public sealed record ModeratedItem(
    Guid Id, Guid WorkspaceId, PostStatus? PostStatus, CommentStatus? CommentStatus, DateTimeOffset? ExpiresAt);

/// <summary>A row of the moderation list. <see cref="PostType"/> and <see cref="PostStatus"/> are null for a comment.</summary>
public sealed record ModerationListRow(
    Guid Id, PostType? PostType, PostStatus? PostStatus, CommentStatus? CommentStatus, bool HiddenByStaff,
    Guid AuthorUserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl,
    string? Text, string? ThumbnailKey, DateTimeOffset CreatedAt);

/// <summary>Staff hide and restore of posts and comments in the session gym (the global tenancy filter applies).</summary>
public interface IContentModerationRepository
{
    /// <summary>The post, reel or story, or null when it is not in the session gym.</summary>
    Task<ModeratedItem?> GetPostAsync(Guid postId, CancellationToken cancellationToken = default);

    /// <summary>The comment, or null when it is not in the session gym.</summary>
    Task<ModeratedItem?> GetCommentAsync(Guid commentId, CancellationToken cancellationToken = default);

    /// <summary>Published to Hidden (reason Moderation) in one conditional update. False when it was not Published.</summary>
    Task<bool> TryHidePostAsync(Guid postId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Hidden by staff to <paramref name="target"/> in one conditional update. A post hidden because its author left stays hidden.
    /// False when nothing changed.
    /// </summary>
    Task<bool> TryRestorePostAsync(Guid postId, PostStatus target, CancellationToken cancellationToken = default);

    /// <summary>Published to Hidden in one conditional update. False when it was not Published.</summary>
    Task<bool> TryHideCommentAsync(Guid commentId, CancellationToken cancellationToken = default);

    /// <summary>Hidden to Published in one conditional update. A deleted comment stays deleted. False when nothing changed.</summary>
    Task<bool> TryRestoreCommentAsync(Guid commentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of the posts and comments that match, newest first with the id as tie-break, and the count of all matches.
    /// An empty list of types or statuses leaves that source out.
    /// </summary>
    Task<(List<ModerationListRow> Rows, int Total)> ListAsync(
        IReadOnlyList<PostType> postTypes, IReadOnlyList<PostStatus> postStatuses, IReadOnlyList<CommentStatus> commentStatuses,
        PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>The metadata of the latest "Hidden" activity log entry of each of these posts or comments.</summary>
    Task<Dictionary<Guid, string?>> GetLatestHiddenMetadataAsync(
        Guid workspaceId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);
}
