using Core.Domain.Social;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A post that the session gym's members can see right now.</summary>
public sealed record VisiblePost(Guid Id, PostType Type, Guid AuthorUserId);

/// <summary>One person who watched a story.</summary>
public sealed record StoryViewerRow(
    Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl, DateTimeOffset ViewedAt);

/// <summary>Writes of the social feed's posts in the session gym (the global tenancy filter applies).</summary>
public interface IPostRepository
{
    /// <summary>Whether a post of this gym, in any status, already uses the media asset.</summary>
    Task<bool> IsMediaUsedAsync(Guid mediaAssetId, CancellationToken cancellationToken = default);

    /// <summary>Saves the post; false when another post took its media asset first (unique index).</summary>
    Task<bool> TryAddAsync(Post post, CancellationToken cancellationToken = default);

    /// <summary>
    /// The post when members can see it: published, a story not yet expired, its media Ready, and not written during a stay whose gym
    /// content is hidden. Null for anything else (also another gym's id).
    /// </summary>
    Task<VisiblePost?> GetVisibleAsync(Guid postId, CancellationToken cancellationToken = default);

    /// <summary>Marks the post Deleted when <paramref name="userId"/> wrote it; false for anyone else's or an already deleted one.</summary>
    Task<bool> TryDeleteOwnAsync(Guid postId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Records the view and adds one to the story's view count; nothing when this person already viewed it.</summary>
    Task AddViewAsync(Guid workspaceId, Guid postId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The story's viewers, latest first by (ViewedAt, UserId), after <paramref name="before"/>.</summary>
    Task<List<StoryViewerRow>> ListViewersAsync(
        Guid postId, (DateTimeOffset ViewedAt, Guid ViewerUserId)? before, int take, CancellationToken cancellationToken = default);
}
