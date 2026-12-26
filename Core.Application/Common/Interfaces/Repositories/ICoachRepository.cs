using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A coach's name parts, as listed for the gym.</summary>
public sealed record CoachRow(Guid UserId, string? FirstName, string? LastName, string? Username, string? AvatarUrl);

/// <summary>
/// Coaches of a gym with their weekly hours and time off. A coach is an active member holding the seeded Coach role.
/// Hours and time off are subject to the tenancy filter: only the session gym's rows are visible.
/// </summary>
public interface ICoachRepository
{
    Task<List<CoachRow>> ListCoachesAsync(Guid workspaceId, CancellationToken cancellationToken = default);

    Task<bool> IsActiveCoachAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    Task<List<CoachAvailability>> ListWeeklyAsync(Guid coachUserId, CancellationToken cancellationToken = default);

    Task<List<CoachTimeOff>> ListTimeOffAsync(Guid coachUserId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the coach's whole weekly set in one transaction; concurrent replaces of one coach run in turn.</summary>
    Task ReplaceWeeklyAsync(Guid workspaceId, Guid coachUserId, IReadOnlyList<CoachAvailability> weekly, CancellationToken cancellationToken = default);

    /// <summary>Tracked, or null when the id is not this coach's in the session gym.</summary>
    Task<CoachTimeOff?> FindTimeOffAsync(Guid coachUserId, Guid timeOffId, CancellationToken cancellationToken = default);

    void Add(CoachTimeOff timeOff);

    void Remove(CoachTimeOff timeOff);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
