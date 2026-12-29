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
}
