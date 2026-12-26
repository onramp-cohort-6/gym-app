using DomainCheckIn = Core.Domain.CheckIns.CheckIn;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Check-ins of the session gym. Subject to the tenancy filter: only the session gym is visible.</summary>
public interface ICheckInRepository
{
    /// <summary>True when the member already has an accepted check-in on this gym-local day.</summary>
    Task<bool> AcceptedExistsAsync(Guid userId, DateOnly localDate, CancellationToken cancellationToken = default);

    /// <summary>Number of accepted check-ins of the member between two gym-local dates, both included.</summary>
    Task<int> CountAcceptedAsync(Guid userId, DateOnly fromLocalDate, DateOnly toLocalDate, CancellationToken cancellationToken = default);

    /// <summary>Saves a refused attempt (history; refused attempts may repeat).</summary>
    Task AddRefusedAsync(DomainCheckIn refused, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves an accepted check-in. False when another accepted check-in of the same member and gym-local day already
    /// exists (the unique index, so two parallel scans cannot both pass); the entity is then not tracked any more.
    /// </summary>
    Task<bool> TryAddAcceptedAsync(DomainCheckIn accepted, CancellationToken cancellationToken = default);
}
