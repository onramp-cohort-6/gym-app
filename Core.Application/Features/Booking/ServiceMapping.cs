using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;
using DomainKind = Core.Domain.Bookings.ServiceKind;
using ContractKind = Core.Application.Features.Booking.Contracts.ServiceKind;

namespace Core.Application.Features.Booking;

/// <summary>
/// Builds the service DTOs. No table links a service to a coach or a space, so both come from the service's upcoming
/// sessions: <c>coaches[]</c> is every coach of them (soonest first), <c>spaceName</c> the space of the next one.
/// A service without upcoming sessions has neither.
/// </summary>
internal static class ServiceMapping
{
    public static DomainKind ToDomain(ContractKind kind) => kind == ContractKind.Class ? DomainKind.Class : DomainKind.Personal;

    private static ContractKind ToContract(DomainKind kind) => kind == DomainKind.Class ? ContractKind.Class : ContractKind.Personal;

    /// <param name="upcoming">This service's upcoming sessions, earliest first.</param>
    /// <param name="day">The requested gym-local day in UTC, so the next session is one of that day; null = any.</param>
    public static ServiceListItemDto ToListItem(
        Service service, IReadOnlyList<UpcomingSessionRow> upcoming, (DateTimeOffset Start, DateTimeOffset End)? day = null)
    {
        var next = day is { } range
            ? upcoming.FirstOrDefault(s => s.StartsAt >= range.Start && s.StartsAt < range.End)
            : upcoming.Count > 0 ? upcoming[0] : null;

        return new ServiceListItemDto(service.Id, service.Name, ToContract(service.Kind), service.Description,
            service.DurationMinutes, service.Price, service.RequiresApproval, Coaches(upcoming), Next(next), service.IsActive);
    }

    /// <param name="upcoming">This service's upcoming sessions, earliest first.</param>
    public static ServiceDto ToDto(Service service, IReadOnlyList<UpcomingSessionRow> upcoming)
    {
        var next = upcoming.Count > 0 ? upcoming[0] : null;
        return new ServiceDto(service.Id, service.Name, ToContract(service.Kind), service.Description, service.DurationMinutes,
            service.Price, service.RequiresApproval, Coaches(upcoming), Next(next), service.IsActive, service.DefaultCapacity,
            next?.SpaceName, service.RequiresCoach);
    }

    private static NextSessionDto? Next(UpcomingSessionRow? s) =>
        s is null ? null : new NextSessionDto(s.SessionId, s.StartsAt, Math.Max(0, s.Capacity - s.Booked));

    // Title is free text in the contract, but no table stores one yet.
    private static List<CoachRef> Coaches(IReadOnlyList<UpcomingSessionRow> upcoming) =>
        [.. upcoming
            .Where(s => s.CoachUserId is not null)
            .DistinctBy(s => s.CoachUserId)
            .Select(s => new CoachRef(s.CoachUserId!.Value, DisplayName(s), s.CoachAvatarUrl, Title: null))];

    private static string DisplayName(UpcomingSessionRow s)
    {
        var name = $"{s.CoachFirstName} {s.CoachLastName}".Trim();
        return name.Length > 0 ? name : s.CoachUsername ?? "Coach";
    }
}
