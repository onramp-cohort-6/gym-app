namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>The counted tiles of one gym's dashboard.</summary>
public sealed record GymDashboardCounts(int Members, int CheckIns, int Bookings, int OpenReports);

public interface IGymDashboardRepository
{
    /// <summary>
    /// Counts for one gym: active members (deleted users left out), accepted check-ins on <paramref name="today"/>, bookings holding a place in
    /// non-cancelled sessions starting in [<paramref name="dayStartUtc"/>, <paramref name="dayEndUtc"/>) and report
    /// cases that are Open or InReview.
    /// </summary>
    Task<GymDashboardCounts> GetCountsAsync(
        Guid workspaceId, DateOnly today, DateTimeOffset dayStartUtc, DateTimeOffset dayEndUtc, CancellationToken cancellationToken = default);
}
