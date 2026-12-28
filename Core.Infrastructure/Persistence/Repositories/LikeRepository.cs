using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class LikeRepository(CoreDbContext dbContext) : ILikeRepository
{
    // The like row and the stored count change in one transaction. The insert is guarded by the primary key (ON CONFLICT DO NOTHING),
    // so two taps that arrive together add one row, and only the request that added it adds one to the count.
    public Task<int> SetPostLikeAsync(Guid workspaceId, Guid postId, Guid userId, bool liked, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            var changed = liked
                ? await dbContext.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO "PostLikes" ("PostId", "UserId", "WorkspaceId", "CreatedAt")
                    VALUES ({postId}, {userId}, {workspaceId}, {DateTimeOffset.UtcNow}) ON CONFLICT DO NOTHING
                    """, cancellationToken)
                : await dbContext.PostLikes.Where(l => l.PostId == postId && l.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            var delta = liked ? 1 : -1;
            if (changed > 0)
            {
                await dbContext.Posts.Where(p => p.Id == postId)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.LikeCount, p => Math.Max(p.LikeCount + delta, 0)), cancellationToken);
            }

            return await dbContext.Posts.Where(p => p.Id == postId).Select(p => p.LikeCount).FirstAsync(cancellationToken);
        }, cancellationToken);

    public Task<int> SetCommentLikeAsync(Guid workspaceId, Guid commentId, Guid userId, bool liked, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            var changed = liked
                ? await dbContext.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO "CommentLikes" ("CommentId", "UserId", "WorkspaceId", "CreatedAt")
                    VALUES ({commentId}, {userId}, {workspaceId}, {DateTimeOffset.UtcNow}) ON CONFLICT DO NOTHING
                    """, cancellationToken)
                : await dbContext.CommentLikes.Where(l => l.CommentId == commentId && l.UserId == userId).ExecuteDeleteAsync(cancellationToken);
            var delta = liked ? 1 : -1;
            if (changed > 0)
            {
                await dbContext.Comments.Where(c => c.Id == commentId)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.LikeCount, c => Math.Max(c.LikeCount + delta, 0)), cancellationToken);
            }

            return await dbContext.Comments.Where(c => c.Id == commentId).Select(c => c.LikeCount).FirstAsync(cancellationToken);
        }, cancellationToken);

    private async Task<int> RunAsync(Func<Task<int>> work, CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var count = await work();
            await transaction.CommitAsync(cancellationToken);
            return count;
        });
    }
}
