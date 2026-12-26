using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class CoachRepository(CoreDbContext dbContext) : ICoachRepository
{
    private IQueryable<WorkspaceMembership> Coaches(Guid workspaceId) =>
        dbContext.WorkspaceMemberships.AsNoTracking().Where(m =>
            m.WorkspaceId == workspaceId && m.RoleId == GymRoles.CoachId && m.IsActive && m.User.IsActive && !m.User.IsDeleted);

    public Task<List<CoachRow>> ListCoachesAsync(Guid workspaceId, CancellationToken cancellationToken = default)
        => Coaches(workspaceId)
            .Select(m => new CoachRow(m.UserId, m.User.FirstName, m.User.LastName, m.User.Username, m.User.ProfilePicUrl))
            .ToListAsync(cancellationToken);

    public Task<bool> IsActiveCoachAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
        => Coaches(workspaceId).AnyAsync(m => m.UserId == userId, cancellationToken);

    public Task<List<CoachAvailability>> ListWeeklyAsync(Guid coachUserId, CancellationToken cancellationToken = default)
        => dbContext.CoachAvailability.AsNoTracking().Where(a => a.CoachUserId == coachUserId).ToListAsync(cancellationToken);

    public Task<List<CoachTimeOff>> ListTimeOffAsync(Guid coachUserId, CancellationToken cancellationToken = default)
        => dbContext.CoachTimeOff.AsNoTracking().Where(t => t.CoachUserId == coachUserId)
            .OrderBy(t => t.StartsAt).ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);

    public async Task ReplaceWeeklyAsync(
        Guid workspaceId, Guid coachUserId, IReadOnlyList<CoachAvailability> weekly, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            // Without the lock two replaces could both insert and leave overlapping blocks.
            await dbContext.Database.ExecuteSqlAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({$"coach-hours:{workspaceId}:{coachUserId}"}, 0))", cancellationToken);

            var current = await dbContext.CoachAvailability.Where(a => a.CoachUserId == coachUserId).ToListAsync(cancellationToken);
            dbContext.CoachAvailability.RemoveRange(current);
            dbContext.CoachAvailability.AddRange(weekly);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    public Task<CoachTimeOff?> FindTimeOffAsync(Guid coachUserId, Guid timeOffId, CancellationToken cancellationToken = default)
        => dbContext.CoachTimeOff.FirstOrDefaultAsync(t => t.Id == timeOffId && t.CoachUserId == coachUserId, cancellationToken);

    public void Add(CoachTimeOff timeOff) => dbContext.CoachTimeOff.Add(timeOff);

    public void Remove(CoachTimeOff timeOff) => dbContext.CoachTimeOff.Remove(timeOff);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
