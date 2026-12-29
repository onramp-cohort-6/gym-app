using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class ContentModerationRepository(CoreDbContext dbContext) : IContentModerationRepository
{
    public Task<ModeratedItem?> GetPostAsync(Guid postId, CancellationToken cancellationToken = default)
        => dbContext.Posts.AsNoTracking().Where(p => p.Id == postId)
            .Select(p => new ModeratedItem(p.Id, p.WorkspaceId, p.Status, null, p.ExpiresAt))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ModeratedItem?> GetCommentAsync(Guid commentId, CancellationToken cancellationToken = default)
        => dbContext.Comments.AsNoTracking().Where(c => c.Id == commentId)
            .Select(c => new ModeratedItem(c.Id, c.WorkspaceId, null, c.Status, null))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> TryHidePostAsync(Guid postId, CancellationToken cancellationToken = default)
        => await dbContext.Posts.Where(p => p.Id == postId && p.Status == PostStatus.Published)
            .ExecuteUpdateAsync(u => u
                .SetProperty(p => p.Status, PostStatus.Hidden)
                .SetProperty(p => p.HiddenReason, PostHiddenReason.Moderation), cancellationToken) > 0;

    public async Task<bool> TryRestorePostAsync(Guid postId, PostStatus target, CancellationToken cancellationToken = default)
        => await dbContext.Posts
            .Where(p => p.Id == postId && p.Status == PostStatus.Hidden && p.HiddenReason == PostHiddenReason.Moderation)
            .ExecuteUpdateAsync(u => u
                .SetProperty(p => p.Status, target)
                .SetProperty(p => p.HiddenReason, (PostHiddenReason?)null), cancellationToken) > 0;

    public async Task<bool> TryHideCommentAsync(Guid commentId, CancellationToken cancellationToken = default)
        => await dbContext.Comments.Where(c => c.Id == commentId && c.Status == CommentStatus.Published)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.Status, CommentStatus.Hidden), cancellationToken) > 0;

    public async Task<bool> TryRestoreCommentAsync(Guid commentId, CancellationToken cancellationToken = default)
        => await dbContext.Comments.Where(c => c.Id == commentId && c.Status == CommentStatus.Hidden)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.Status, CommentStatus.Published), cancellationToken) > 0;
}
