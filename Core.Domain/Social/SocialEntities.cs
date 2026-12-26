using Core.Domain.Common;

namespace Core.Domain.Social;

/// <summary>What a post is (ER: <c>Posts.Type</c>). Reels and stories are posts.</summary>
public enum PostType
{
    Post = 1,
    Reel = 2,
    Story = 3,
}

/// <summary>State of a post (ER: <c>Posts.Status</c>).</summary>
public enum PostStatus
{
    /// <summary>Waiting for its media.</summary>
    Pending = 1,
    Published = 2,
    Hidden = 3,

    /// <summary>A story past its expiry.</summary>
    Expired = 4,
    Deleted = 5,
}

/// <summary>Why a post is hidden.</summary>
public enum PostHiddenReason
{
    Moderation = 1,
    MemberLeft = 2,
}

/// <summary>State of a comment (ER: <c>Comments.Status</c>).</summary>
public enum CommentStatus
{
    Published = 1,
    Hidden = 2,
    Deleted = 3,
}

/// <summary>A post, reel or story of one gym. Every active member of the gym sees it.</summary>
public sealed class Post : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid AuthorUserId { get; set; }
    public PostType Type { get; set; }
    public string? Caption { get; set; }

    /// <summary>One image or video; shown only once the media is ready.</summary>
    public Guid? MediaAssetId { get; set; }

    public PostStatus Status { get; set; } = PostStatus.Pending;
    public PostHiddenReason? HiddenReason { get; set; }

    /// <summary>Stories only.</summary>
    public DateTimeOffset? ExpiresAt { get; set; }

    /// <summary>Stored count, not used for stories.</summary>
    public int LikeCount { get; set; }

    /// <summary>Stored count, not used for stories.</summary>
    public int CommentCount { get; set; }

    /// <summary>Stored count, stories and reels.</summary>
    public int ViewCount { get; set; }
}

/// <summary>A comment on a post, or a reply to a comment (one reply level).</summary>
public sealed class Comment : AuditableEntity, IGymScoped
{
    public Guid WorkspaceId { get; set; }
    public Guid PostId { get; set; }
    public Guid AuthorUserId { get; set; }

    /// <summary>The comment this one replies to; null for a top-level comment.</summary>
    public Guid? ParentCommentId { get; set; }

    public string Body { get; set; } = null!;
    public CommentStatus Status { get; set; } = CommentStatus.Published;
    public int LikeCount { get; set; }
    public int ReplyCount { get; set; }

    /// <summary>Image in a comment (V2).</summary>
    public Guid? MediaAssetId { get; set; }
}

/// <summary>One member's like on a post. The key is (PostId, UserId).</summary>
public sealed class PostLike : IGymScoped
{
    public Guid PostId { get; set; }
    public Guid UserId { get; set; }
    public Guid WorkspaceId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>One member's like on a comment. The key is (CommentId, UserId).</summary>
public sealed class CommentLike : IGymScoped
{
    public Guid CommentId { get; set; }
    public Guid UserId { get; set; }
    public Guid WorkspaceId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>One member's view of a story. The key is (PostId, ViewerUserId).</summary>
public sealed class StoryView : IGymScoped
{
    public Guid PostId { get; set; }
    public Guid ViewerUserId { get; set; }
    public Guid WorkspaceId { get; set; }
    public DateTimeOffset ViewedAt { get; set; }
}
