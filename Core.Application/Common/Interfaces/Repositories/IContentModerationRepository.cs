using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>The facts about a post or comment that staff moderation needs.</summary>
public sealed record ModeratedItem(
    Guid Id, Guid WorkspaceId, PostStatus? PostStatus, CommentStatus? CommentStatus, DateTimeOffset? ExpiresAt);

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
}
