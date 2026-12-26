using Microsoft.EntityFrameworkCore;
using Core.Application.Common;
using Core.Application.Common.Interfaces.Repositories;
using Core.Domain.Bookings;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Repositories;

public sealed class SessionRepository(CoreDbContext dbContext) : ISessionRepository
{
    public async Task<Result<T>> RunExclusiveAsync<T>(
        Guid workspaceId, Guid? coachUserId, Guid? spaceId, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default)
    {
        // Retrying execution strategies refuse a user transaction unless it runs inside the strategy.
        var strategy = dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // Locks are taken in one fixed order so two requests that share a coach and a space cannot wait on each other.
            var keys = new List<string>();
            if (coachUserId is { } coach)
                keys.Add($"session-coach:{workspaceId}:{coach}");
            if (spaceId is { } space)
                keys.Add($"session-space:{workspaceId}:{space}");
            foreach (var key in keys.Order(StringComparer.Ordinal))
            {
                await dbContext.Database.ExecuteSqlAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))", cancellationToken);
            }

            var result = await work();
            if (result.IsSuccess)
                await transaction.CommitAsync(cancellationToken);
            return result;
        });
    }

    public Task<Session?> GetSessionAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Sessions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<Space?> GetSpaceAsync(Guid id, CancellationToken cancellationToken = default)
        => dbContext.Spaces.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<bool> CoachIsBusyAsync(
        Guid coachUserId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default)
        => dbContext.Sessions.AsNoTracking().AnyAsync(s =>
            s.CoachUserId == coachUserId && s.Status == SessionStatus.Scheduled && s.Id != exceptSessionId
            && s.StartsAt < endsAt && s.EndsAt > startsAt, cancellationToken);

    public Task<int> CountInSpaceAsync(
        Guid spaceId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default)
        => dbContext.Sessions.AsNoTracking().CountAsync(s =>
            s.SpaceId == spaceId && s.Status == SessionStatus.Scheduled && s.Id != exceptSessionId
            && s.StartsAt < endsAt && s.EndsAt > startsAt, cancellationToken);

    public void Add(Session session) => dbContext.Sessions.Add(session);

    public void Add(SessionSeries series) => dbContext.SessionSeries.Add(series);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
