using Core.Domain.Points;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>A usable gym and its time zone id.</summary>
public sealed record JobGym(Guid Id, string TimeZoneId);

/// <summary>The streak columns of one member's <c>MemberPoints</c> row.</summary>
public sealed record StreakRow(Guid UserId, int StreakWeeks, int BestStreakWeeks, DateOnly? StreakWeekStart);

/// <summary>An accepted check-in that came 14 or more days after the member's previous one.</summary>
public sealed record ComebackCheckIn(Guid CheckInId, Guid UserId, DateOnly LocalDate, DateTimeOffset CheckedInAt);

/// <summary>One ledger sum that differs from the stored balance.</summary>
public sealed record LedgerMismatch(Guid WorkspaceId, Guid UserId, int Balance, int LedgerSum);

/// <summary>
/// What the points jobs (M4.10-B) read and write besides the ledger. A job works for one gym at a time: the caller sets the
/// tenant scope with <c>ITenantScope.UseWorkspace</c>, and every method also names the gym.
/// </summary>
public interface IPointsJobRepository
{
    /// <summary>Gyms that are Managed, active and not suspended, with a time zone.</summary>
    Task<IReadOnlyList<JobGym>> ListGymsAsync(CancellationToken cancellationToken = default);

    /// <summary>Members of the gym whose streak has not been counted up to <paramref name="weekStart"/> yet (never counted, or counted for an earlier week).</summary>
    Task<IReadOnlyList<StreakRow>> ListStreakRowsAsync(Guid workspaceId, DateOnly weekStart, CancellationToken cancellationToken = default);

    /// <summary>Gym-local dates of the accepted check-ins between two dates (both included), one entry per member and day.</summary>
    Task<IReadOnlyList<(Guid UserId, DateOnly LocalDate)>> ListAcceptedDatesAsync(Guid workspaceId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the member's new streak, only while <c>StreakWeekStart</c> still equals <paramref name="expectedStart"/> (so a second
    /// run, or a parallel one, cannot count the same week twice). False when it no longer does.
    /// </summary>
    Task<bool> TrySetStreakAsync(Guid workspaceId, Guid userId, DateOnly? expectedStart, int streakWeeks, int bestStreakWeeks, DateOnly weekStart, CancellationToken cancellationToken = default);

    /// <summary>
    /// Accepted check-ins since <paramref name="fromDate"/> of members with an active membership, whose previous accepted check-in is
    /// at least <paramref name="gapDays"/> days earlier, and that were not paid a comeback yet.
    /// </summary>
    Task<IReadOnlyList<ComebackCheckIn>> ListUnpaidComebacksAsync(Guid workspaceId, DateOnly fromDate, int gapDays, CancellationToken cancellationToken = default);

    /// <summary>The ranked members of a closed period: gym members (role Member) with an active membership and account who did not hide themselves, with the points they earned (more than 0).</summary>
    Task<IReadOnlyList<(Guid UserId, int Points)>> ListEarnedInPeriodAsync(Guid workspaceId, DateTimeOffset startUtc, DateTimeOffset endUtc, CancellationToken cancellationToken = default);

    /// <summary>True when the gym already has a monthly snapshot starting on this date.</summary>
    Task<bool> SnapshotExistsAsync(Guid workspaceId, DateOnly periodStart, CancellationToken cancellationToken = default);

    /// <summary>Saves a snapshot with its entries. False when the gym already has one for that month (a parallel run won).</summary>
    Task<bool> TryAddSnapshotAsync(LeaderboardSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>Members, in any gym, whose stored balance differs from the sum of their ledger rows (at most <paramref name="take"/>), and how many there are in all.</summary>
    Task<(IReadOnlyList<LedgerMismatch> Rows, int Total)> ListLedgerMismatchesAsync(int take, CancellationToken cancellationToken = default);
}
