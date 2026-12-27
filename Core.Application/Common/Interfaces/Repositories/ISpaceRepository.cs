using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Spaces of the session gym with their weekly hours. Every read is subject to the tenancy filter.</summary>
public interface ISpaceRepository
{
    /// <summary>Not tracked: every space with its hours, by name.</summary>
    Task<IReadOnlyList<Space>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Tracked space without its hours, or null.</summary>
    Task<Space?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Does another space of the gym already have this name?</summary>
    Task<bool> NameTakenAsync(string name, Guid? exceptId, CancellationToken cancellationToken = default);

    void Add(Space space);

    /// <summary>
    /// Saves the space and replaces its whole set of hours in one transaction under a lock per space, so two saves of one space run in turn.
    /// False when the name is already taken (the unique index decided a race).
    /// </summary>
    Task<bool> SaveWithHoursAsync(Space space, IReadOnlyList<SpaceHours> hours, CancellationToken cancellationToken = default);
}
