using Microsoft.EntityFrameworkCore;
using Npgsql;
using Core.Application.Common.Interfaces.Repositories;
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
}
