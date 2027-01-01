using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Media;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class PostRepository(CoreDbContext dbContext) : IPostRepository
{
    public Task<bool> IsMediaUsedAsync(Guid mediaAssetId, CancellationToken cancellationToken = default) =>
        dbContext.Posts.AnyAsync(p => p.MediaAssetId == mediaAssetId, cancellationToken);

    public async Task<bool> TryAddAsync(Post post, CancellationToken cancellationToken = default)
    {
        dbContext.Posts.Add(post);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Posts_MediaAssetId",
        })
        {
            dbContext.Entry(post).State = EntityState.Detached;
            return false;
        }
    }

    public Task<VisiblePost?> GetVisibleAsync(Guid postId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        return dbContext.Posts.AsNoTracking()
            .Where(p => p.Id == postId && p.Status == PostStatus.Published && (p.ExpiresAt == null || p.ExpiresAt > now))
            .Where(p => !dbContext.WorkspaceMemberships.Any(w =>
                w.UserId == p.AuthorUserId && w.WorkspaceId == p.WorkspaceId && w.ContentHiddenAt != null
                && p.CreatedAt >= w.JoinedAt && p.CreatedAt <= (w.LeftAt ?? w.ContentHiddenAt)))
            .Where(p => dbContext.MediaAssets.Any(m => m.Id == p.MediaAssetId && m.WorkspaceId == p.WorkspaceId && m.Status == MediaStatus.Ready))
            .Select(p => new VisiblePost(p.Id, p.Type, p.AuthorUserId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> TryDeleteOwnAsync(Guid postId, Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Posts
            .Where(p => p.Id == postId && p.AuthorUserId == userId && p.Status != PostStatus.Deleted)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PostStatus.Deleted), cancellationToken) > 0;

    // One transaction, as for likes: the primary key lets one of two parallel calls insert, and only that one counts.
    public Task AddViewAsync(Guid workspaceId, Guid postId, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var added = await dbContext.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "StoryViews" ("PostId", "ViewerUserId", "WorkspaceId", "ViewedAt")
                VALUES ({postId}, {userId}, {workspaceId}, {DateTimeOffset.UtcNow}) ON CONFLICT DO NOTHING
                """, cancellationToken);
            if (added > 0)
            {
                await dbContext.Posts.Where(p => p.Id == postId)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.ViewCount, p => p.ViewCount + 1), cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        });

    public Task<List<StoryViewerRow>> ListViewersAsync(
        Guid postId, (DateTimeOffset ViewedAt, Guid ViewerUserId)? before, int take, CancellationToken cancellationToken = default)
    {
        var views = dbContext.StoryViews.AsNoTracking().Where(v => v.PostId == postId);
        if (before is { } b)
            views = views.Where(v => v.ViewedAt < b.ViewedAt || (v.ViewedAt == b.ViewedAt && v.ViewerUserId.CompareTo(b.ViewerUserId) < 0));

        var rows =
            from v in views
            join u in dbContext.Users on v.ViewerUserId equals u.Id
            orderby v.ViewedAt descending, v.ViewerUserId descending
            select new StoryViewerRow(u.Id, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl, v.ViewedAt);

        return rows.Take(take).ToListAsync(cancellationToken);
    }
}
