using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Sessions, series and the checks that need other sessions. Every read is subject to the tenancy filter.</summary>
public interface ISessionRepository
{
    /// <summary>
    /// Runs <paramref name="work"/> in one transaction holding a lock on the coach and on the space, so two requests for the
    /// same coach or space run in turn and the second one sees the first one's session. Commits only when the result succeeds.
    /// </summary>
    Task<Result<T>> RunExclusiveAsync<T>(
        Guid workspaceId, Guid? coachUserId, Guid? spaceId, Func<Task<Result<T>>> work, CancellationToken cancellationToken = default);

    Task<Session?> GetSessionAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Space?> GetSpaceAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Is the coach in another scheduled session that overlaps this time?</summary>
    Task<bool> CoachIsBusyAsync(Guid coachUserId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default);

    /// <summary>How many other scheduled sessions use the space at the same time.</summary>
    Task<int> CountInSpaceAsync(Guid spaceId, DateTimeOffset startsAt, DateTimeOffset endsAt, Guid? exceptSessionId, CancellationToken cancellationToken = default);

    void Add(Session session);

    void Add(SessionSeries series);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
