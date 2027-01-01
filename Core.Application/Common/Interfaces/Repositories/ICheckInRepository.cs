using Core.Application.Common.Paging;
using Core.Domain.CheckIns;
using DomainCheckIn = Core.Domain.CheckIns.CheckIn;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>One row of the staff check-in log: the attempt with the member's and the corrector's names.</summary>
public sealed record StaffCheckInRecord(
    Guid Id, Guid UserId, string? FirstName, string? LastName, string? Username, DateTimeOffset CheckedInAt, DateOnly LocalDate,
    CheckInStatus Status, CheckInRefusalReason? RefusalReason, CheckInMethod Method, int? DistanceMeters,
    string? CorrectorFirstName, string? CorrectorLastName, string? CorrectorUsername, string? CorrectionReason);

/// <summary>One accepted check-in of a member with the points the ledger holds for it.</summary>
public sealed record MyCheckInRecord(Guid Id, DateTimeOffset CheckedInAt, int PointsEarned);

/// <summary>Check-ins of the session gym. Subject to the tenancy filter: only the session gym is visible.</summary>
public interface ICheckInRepository
{
    /// <summary>True when the member already has an accepted check-in on this gym-local day.</summary>
    Task<bool> AcceptedExistsAsync(Guid userId, DateOnly localDate, CancellationToken cancellationToken = default);

    /// <summary>When the member's accepted check-in of this gym-local day was made; null when there is none.</summary>
    Task<DateTimeOffset?> GetAcceptedAtAsync(Guid userId, DateOnly localDate, CancellationToken cancellationToken = default);

    /// <summary>The member's accepted check-ins, newest first, after the given position. One query, points included.</summary>
    Task<List<MyCheckInRecord>> ListAcceptedAsync(
        Guid userId, (DateTimeOffset At, Guid Id)? after, int take, CancellationToken cancellationToken = default);

    /// <summary>Number of accepted check-ins of the member between two gym-local dates, both included.</summary>
    Task<int> CountAcceptedAsync(Guid userId, DateOnly fromLocalDate, DateOnly toLocalDate, CancellationToken cancellationToken = default);

    /// <summary>Saves a refused attempt (history; refused attempts may repeat).</summary>
    Task AddRefusedAsync(DomainCheckIn refused, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves an accepted check-in. False when another accepted check-in of the same member and gym-local day already
    /// exists (the unique index, so two parallel scans cannot both pass); the entity is then not tracked any more.
    /// </summary>
    Task<bool> TryAddAcceptedAsync(DomainCheckIn accepted, CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of attempts between two gym-local dates (both included), newest first, optionally of one member, one status or
    /// one method. One query, names included.
    /// </summary>
    Task<(List<StaffCheckInRecord> Items, int TotalCount)> ListForStaffAsync(
        DateOnly from, DateOnly to, Guid? userId, CheckInStatus? status, CheckInMethod? method, PageRequest page,
        CancellationToken cancellationToken = default);
}
