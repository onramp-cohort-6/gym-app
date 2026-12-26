using Core.Domain.Bookings;

namespace Core.Application.Common.Interfaces.Repositories;

/// <summary>Where the next page of the service list starts: after this row (newest first).</summary>
public sealed record ServiceCursor(DateTimeOffset CreatedAt, Guid Id);

/// <summary>Which services <c>GET /services</c> lists. <see cref="SessionFrom"/>/<see cref="SessionTo"/> are UTC, both set or both null.</summary>
public sealed record ServiceListFilter(
    bool IncludeInactive,
    ServiceKind? Kind,
    DateTimeOffset? SessionFrom,
    DateTimeOffset? SessionTo,
    ServiceCursor? After,
    int Take);

/// <summary>One scheduled session that has not started yet, with the places taken and its coach and space.</summary>
public sealed record UpcomingSessionRow(
    Guid SessionId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    int Capacity,
    int Booked,
    Guid? CoachUserId,
    string? CoachFirstName,
    string? CoachLastName,
    string? CoachUsername,
    string? CoachAvatarUrl,
    string? SpaceName);

/// <summary>Services of the session gym. Every read is subject to the tenancy filter.</summary>
public interface IGymServiceRepository
{
    /// <summary>Services newest first, at most <see cref="ServiceListFilter.Take"/>.</summary>
    Task<IReadOnlyList<Service>> ListAsync(ServiceListFilter filter, CancellationToken cancellationToken = default);

    /// <summary>One tracked service of the session gym, or null.</summary>
    Task<Service?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Scheduled sessions of these services that start after <paramref name="now"/>, earliest first.</summary>
    Task<IReadOnlyList<UpcomingSessionRow>> ListUpcomingSessionsAsync(
        IReadOnlyCollection<Guid> serviceIds, DateTimeOffset now, CancellationToken cancellationToken = default);

    void Add(Service service);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
