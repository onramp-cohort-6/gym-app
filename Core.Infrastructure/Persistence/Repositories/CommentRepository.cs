using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class CommentRepository(CoreDbContext dbContext) : ICommentRepository
{
    public Task<CommentParent?> GetParentAsync(Guid commentId, CancellationToken cancellationToken = default) =>
        dbContext.Comments.AsNoTracking().Where(c => c.Id == commentId)
            .Select(c => new CommentParent(c.Id, c.PostId, c.ParentCommentId, c.AuthorUserId, c.Status))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<CommentRow>> ListAsync(
        Guid userId, Guid postId, Guid? parentCommentId, (DateTimeOffset CreatedAt, Guid Id)? before, int take,
        CancellationToken cancellationToken = default)
    {
        var comments = dbContext.Comments.AsNoTracking()
            .Where(c => c.PostId == postId && c.ParentCommentId == parentCommentId && c.Status == CommentStatus.Published)
            .Where(c => !dbContext.WorkspaceMemberships.Any(w =>
                w.UserId == c.AuthorUserId && w.WorkspaceId == c.WorkspaceId && w.ContentHiddenAt != null
                && c.CreatedAt >= w.JoinedAt && c.CreatedAt <= (w.LeftAt ?? w.ContentHiddenAt)));
        if (before is { } b)
            comments = comments.Where(c => c.CreatedAt < b.CreatedAt || (c.CreatedAt == b.CreatedAt && c.Id.CompareTo(b.Id) < 0));

        var rows =
            from c in comments
            join u in dbContext.Users on c.AuthorUserId equals u.Id
            orderby c.CreatedAt descending, c.Id descending
            select new CommentRow(
                c.Id, c.PostId, c.ParentCommentId, c.AuthorUserId, u.FirstName, u.LastName, u.Username, u.ProfilePicUrl,
                c.Body, c.CreatedAt, c.LikeCount, c.ReplyCount,
                dbContext.CommentLikes.Any(l => l.CommentId == c.Id && l.UserId == userId));
        return rows.Take(take).ToListAsync(cancellationToken);
    }

    // Rows are always touched in the same order (parent comment, then post), so two requests cannot wait on each other.
    public async Task<AddCommentOutcome> TryAddAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            if (comment.ParentCommentId is { } parentId)
            {
                var parents = await dbContext.Comments
                    .Where(c => c.Id == parentId && c.PostId == comment.PostId && c.Status == CommentStatus.Published)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.ReplyCount, c => c.ReplyCount + 1), cancellationToken);
                if (parents == 0)
                    return AddCommentOutcome.ParentGone;
            }

            var posts = await dbContext.Posts
                .Where(p => p.Id == comment.PostId && p.Status == PostStatus.Published)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.CommentCount, p => p.CommentCount + 1), cancellationToken);
            if (posts == 0)
                return AddCommentOutcome.PostGone;

            dbContext.Comments.Add(comment);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return AddCommentOutcome.Added;
        });
    }

    public async Task<DeleteCommentOutcome> TryDeleteOwnAsync(Guid commentId, Guid userId, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var comment = await dbContext.Comments.AsNoTracking().Where(c => c.Id == commentId)
                .Select(c => new { c.AuthorUserId, c.Status, c.PostId, c.ParentCommentId })
                .FirstOrDefaultAsync(cancellationToken);
            if (comment is null || comment.Status != CommentStatus.Published)
                return DeleteCommentOutcome.NotFound;
            if (comment.AuthorUserId != userId)
                return DeleteCommentOutcome.NotAuthor;

            // The conditional update takes the row lock: a reply that arrives now waits, then finds the comment deleted.
            var deleted = await dbContext.Comments
                .Where(c => c.Id == commentId && c.Status == CommentStatus.Published)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, CommentStatus.Deleted), cancellationToken);
            if (deleted == 0)
                return DeleteCommentOutcome.NotFound;

            // A top-level comment takes its published replies with it; a reply is one comment off its parent's count.
            var removed = 1;
            if (comment.ParentCommentId is { } parentId)
            {
                await dbContext.Comments.Where(c => c.Id == parentId)
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.ReplyCount, c => Math.Max(c.ReplyCount - 1, 0)), cancellationToken);
            }
            else
            {
                removed += await dbContext.Comments.Where(c => c.Id == commentId).Select(c => c.ReplyCount).FirstAsync(cancellationToken);
            }

            await dbContext.Posts.Where(p => p.Id == comment.PostId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.CommentCount, p => Math.Max(p.CommentCount - removed, 0)), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return DeleteCommentOutcome.Deleted;
        });
    }
}
