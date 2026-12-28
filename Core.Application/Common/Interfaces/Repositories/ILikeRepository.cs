namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Likes of posts and comments in the session gym. Both calls are idempotent and answer the count after the change.</summary>
public interface ILikeRepository
{
    /// <summary>Sets or clears the member's like on a post. The count moves only when a like row was really added or removed.</summary>
    Task<int> SetPostLikeAsync(Guid workspaceId, Guid postId, Guid userId, bool liked, CancellationToken cancellationToken = default);

    /// <summary>Sets or clears the member's like on a comment or reply. The count moves only when a like row was really added or removed.</summary>
    Task<int> SetCommentLikeAsync(Guid workspaceId, Guid commentId, Guid userId, bool liked, CancellationToken cancellationToken = default);
}
