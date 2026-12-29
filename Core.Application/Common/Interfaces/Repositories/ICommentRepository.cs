using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One comment or reply with its author and my like flag.</summary>
public sealed record CommentRow(
    Guid Id, Guid PostId, Guid? ParentCommentId, Guid AuthorUserId, string? FirstName, string? LastName, string? Username,
    string? AvatarUrl, string Body, DateTimeOffset CreatedAt, int LikeCount, int ReplyCount, bool LikedByMe);

/// <summary>The few facts the comment handlers need about the comment they reply to.</summary>
public sealed record CommentParent(Guid Id, Guid PostId, Guid? ParentCommentId, Guid AuthorUserId, CommentStatus Status);

public enum AddCommentOutcome { Added, PostGone, ParentGone }

public enum DeleteCommentOutcome { Deleted, NotFound, NotAuthor }

/// <summary>Reads and writes of comments in the session gym (the global tenancy filter applies).</summary>
public interface ICommentRepository
{
    /// <summary>The comment, in any status, or null (also another gym's id).</summary>
    Task<CommentParent?> GetParentAsync(Guid commentId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Published comments of a post (<paramref name="parentCommentId"/> null: top-level ones; otherwise the replies of that comment),
    /// newest first by (CreatedAt, Id), after <paramref name="before"/>. Comments written during a stay whose gym content is hidden
    /// are left out.
    /// </summary>
    Task<List<CommentRow>> ListAsync(
        Guid userId, Guid postId, Guid? parentCommentId, (DateTimeOffset CreatedAt, Guid Id)? before, int take,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the comment and adds one to the post's comment count and, for a reply, to its parent's reply count, in one transaction.
    /// A post or parent that is no longer published changes nothing.
    /// </summary>
    Task<AddCommentOutcome> TryAddAsync(Comment comment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-deletes the author's own published comment and takes it (and, for a top-level comment, its published replies) off the
    /// counts, in one transaction.
    /// </summary>
    Task<DeleteCommentOutcome> TryDeleteOwnAsync(Guid commentId, Guid userId, CancellationToken cancellationToken = default);
}
