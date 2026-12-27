using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class SpaceRepository(CoreDbContext dbContext) : ISpaceRepository
{
    public async Task<IReadOnlyList<Space>> ListAsync(CancellationToken cancellationToken = default)
        => await dbContext.Spaces.AsNoTracking().Include(s => s.Hours).OrderBy(s => s.Name).ThenBy(s => s.Id).ToListAsync(cancellationToken);

    public Task<Space?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Spaces.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> NameTakenAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default)
        => dbContext.Spaces.AsNoTracking().AnyAsync(s => s.Name == name && s.Id != exceptId, cancellationToken);

    public void Add(Space space) => dbContext.Spaces.Add(space);

    public async Task<bool> SaveWithHoursAsync(Space space, IReadOnlyList<SpaceHours> hours, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                // Two saves of one space would both delete the old hours and both insert the new ones.
                var key = $"space-hours:{space.WorkspaceId}:{space.Id}";
                await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);

                // An existing space was read before the lock and EF would write only what changed from that read, so two saves could
                // leave a mix of both. Writing every field inside the lock makes the space exactly one of the two requests.
                if (dbContext.Entry(space).State != EntityState.Added)
                    dbContext.Entry(space).State = EntityState.Modified;

                await dbContext.SpaceHours.Where(h => h.SpaceId == space.Id).ExecuteDeleteAsync(cancellationToken);
                dbContext.SpaceHours.AddRange(hours);
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            });
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }
}
