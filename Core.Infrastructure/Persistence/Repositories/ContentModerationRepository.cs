using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Common.Paging;
using Core.Domain.Media;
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

    public async Task<(List<ModerationListRow> Rows, int Total)> ListAsync(
        IReadOnlyList<PostType> postTypes, IReadOnlyList<PostStatus> postStatuses, IReadOnlyList<CommentStatus> commentStatuses,
        PageRequest page, CancellationToken cancellationToken = default)
    {
        // The database pages over the keys of both tables; the details are then read for that page only.
        var keys = dbContext.Posts.Where(p => postTypes.Contains(p.Type) && postStatuses.Contains(p.Status))
            .Select(p => new { p.Id, p.CreatedAt })
            .Concat(dbContext.Comments.Where(c => commentStatuses.Contains(c.Status))
                .Select(c => new { c.Id, c.CreatedAt }));

        var total = await keys.CountAsync(cancellationToken);
        var ids = await keys.OrderByDescending(k => k.CreatedAt).ThenByDescending(k => k.Id)
            .Skip(page.Skip).Take(page.PageSize).Select(k => k.Id).ToListAsync(cancellationToken);
        if (ids.Count == 0)
            return ([], total);

        // A thumbnail only from Ready media of the same gym, as in the feed.
        var posts = await (
            from p in dbContext.Posts.AsNoTracking().Where(p => ids.Contains(p.Id))
            join u in dbContext.Users on p.AuthorUserId equals u.Id
            select new ModerationListRow(
                p.Id, p.Type, p.Status, null, p.Status == PostStatus.Hidden && p.HiddenReason == PostHiddenReason.Moderation,
                p.AuthorUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl, p.Caption,
                dbContext.MediaAssets
                    .Where(m => m.Id == p.MediaAssetId && m.WorkspaceId == p.WorkspaceId && m.Status == MediaStatus.Ready)
                    .Select(m => m.ThumbnailKey).FirstOrDefault(),
                p.CreatedAt)).ToListAsync(cancellationToken);
        var comments = await (
            from c in dbContext.Comments.AsNoTracking().Where(c => ids.Contains(c.Id))
            join u in dbContext.Users on c.AuthorUserId equals u.Id
            select new ModerationListRow(
                c.Id, null, null, c.Status, c.Status == CommentStatus.Hidden,
                c.AuthorUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl, c.Body, null, c.CreatedAt))
            .ToListAsync(cancellationToken);

        var byId = posts.Concat(comments).ToDictionary(r => r.Id);
        return ([.. ids.Where(byId.ContainsKey).Select(id => byId[id])], total);
    }

    // The activity log has no tenant filter, so the gym is named here.
    public Task<Dictionary<Guid, string?>> GetLatestHiddenMetadataAsync(
        Guid workspaceId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
        => dbContext.ActivityLogs.AsNoTracking()
            .Where(a => a.WorkspaceId == workspaceId && a.Action == "Hidden"
                && (a.EntityType == "Post" || a.EntityType == "Comment") && ids.Contains(a.EntityId))
            .GroupBy(a => a.EntityId)
            .Select(g => g.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id).First())
            .ToDictionaryAsync(a => a.EntityId, a => a.Metadata, cancellationToken);
}
