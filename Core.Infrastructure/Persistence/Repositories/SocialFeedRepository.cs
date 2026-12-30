using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Media;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class SocialFeedRepository(CoreDbContext dbContext) : ISocialFeedRepository
{
    public Task<List<FeedPostRow>> ListFeedAsync(
        Guid userId, (DateTimeOffset CreatedAt, Guid Id)? before, int take, CancellationToken cancellationToken = default)
    {
        var posts = PublishedAndNotHidden().Where(p => p.Type == PostType.Post || p.Type == PostType.Reel);
        if (before is { } b)
            posts = posts.Where(p => p.CreatedAt < b.CreatedAt || (p.CreatedAt == b.CreatedAt && p.Id.CompareTo(b.Id) < 0));

        // The keys do not tie a post's media to its gym, so the join does.
        var rows =
            from p in posts
            join m in dbContext.MediaAssets on p.MediaAssetId equals m.Id
            where m.WorkspaceId == p.WorkspaceId && m.Status == MediaStatus.Ready
            join u in dbContext.Users on p.AuthorUserId equals u.Id
            orderby p.CreatedAt descending, p.Id descending
            select new FeedPostRow(
                p.Id, p.Type, p.AuthorUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
                p.Caption, m.Id, m.ObjectKey, m.ThumbnailKey, m.Width, m.Height, p.CreatedAt,
                p.ExpiresAt, p.LikeCount, p.CommentCount, p.ViewCount,
                dbContext.PostLikes.Any(l => l.PostId == p.Id && l.UserId == userId));

        return rows.Take(take).ToListAsync(cancellationToken);
    }

    public Task<List<StoryRow>> ListActiveStoriesAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var stories = PublishedAndNotHidden().Where(p => p.Type == PostType.Story && p.ExpiresAt > now);
        var rows =
            from p in stories
            join m in dbContext.MediaAssets on p.MediaAssetId equals m.Id
            where m.WorkspaceId == p.WorkspaceId && m.Status == MediaStatus.Ready
            join u in dbContext.Users on p.AuthorUserId equals u.Id
            orderby p.CreatedAt, p.Id
            select new StoryRow(
                p.Id, p.AuthorUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl, p.Caption, m.ObjectKey,
                p.CreatedAt, p.ExpiresAt!.Value,
                p.AuthorUserId == userId || dbContext.StoryViews.Any(v => v.PostId == p.Id && v.ViewerUserId == userId));

        return rows.ToListAsync(cancellationToken);
    }

    private IQueryable<Post> PublishedAndNotHidden() => dbContext.Posts.AsNoTracking()
        .Where(p => p.Status == PostStatus.Published)
        .Where(p => !dbContext.WorkspaceMemberships.Any(w =>
            w.UserId == p.AuthorUserId && w.WorkspaceId == p.WorkspaceId && w.ContentHiddenAt != null
            && p.CreatedAt >= w.JoinedAt && p.CreatedAt <= (w.LeftAt ?? w.ContentHiddenAt)));
}
