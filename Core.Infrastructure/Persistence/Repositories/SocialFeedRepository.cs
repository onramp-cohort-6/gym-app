using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Media;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class SocialFeedRepository(CoreDbContext dbContext) : ISocialFeedRepository
{
    public Task<List<FeedPostRow>> ListFeedAsync(
        Guid userId, (DateTimeOffset CreatedAt, Guid Id)? before, int take, bool reelsOnly = false,
        CancellationToken cancellationToken = default)
    {
        var posts = PublishedAndNotHidden().Where(p => p.Type == PostType.Reel || (!reelsOnly && p.Type == PostType.Post));
        if (before is { } b)
            posts = posts.Where(p => p.CreatedAt < b.CreatedAt || (p.CreatedAt == b.CreatedAt && p.Id.CompareTo(b.Id) < 0));

        return Rows(posts.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id), userId, ownUnready: false)
            .Take(take).ToListAsync(cancellationToken);
    }

    public Task<FeedPostRow?> GetPostAsync(Guid postId, Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var post = PublishedAndNotHidden().Where(p => p.Id == postId && (p.ExpiresAt == null || p.ExpiresAt > now));
        return Rows(post, userId, ownUnready: true).FirstOrDefaultAsync(cancellationToken);
    }

    // The keys do not tie a post's media to its gym, so the join does.
    private IQueryable<FeedPostRow> Rows(IQueryable<Post> posts, Guid userId, bool ownUnready) =>
        from p in posts
        join m in dbContext.MediaAssets on p.MediaAssetId equals m.Id
        where m.WorkspaceId == p.WorkspaceId
            && (m.Status == MediaStatus.Ready || (ownUnready && p.AuthorUserId == userId && m.Status != MediaStatus.Failed))
        join u in dbContext.Users on p.AuthorUserId equals u.Id
        select new FeedPostRow(
            p.Id, p.Type, p.AuthorUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
            p.Caption, m.Id, m.ObjectKey, m.ThumbnailKey, m.Width, m.Height, p.CreatedAt,
            p.ExpiresAt, p.LikeCount, p.CommentCount, p.ViewCount,
            dbContext.PostLikes.Any(l => l.PostId == p.Id && l.UserId == userId), m.Status == MediaStatus.Ready);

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
