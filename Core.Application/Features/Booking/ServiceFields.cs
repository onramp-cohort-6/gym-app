using Core.Application.Features.Booking.Contracts;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking;

/// <summary>Copies a validated request body onto a service.</summary>
internal static class ServiceFields
{
    public static void Apply(Service service, SaveServiceRequest body)
    {
        service.Name = body.Name.Trim();
        service.Kind = ServiceMapping.ToDomain(body.Kind);
        service.Description = string.IsNullOrWhiteSpace(body.Description) ? null : body.Description.Trim();
        service.DurationMinutes = body.DurationMinutes;
        service.DefaultCapacity = body.DefaultCapacity;
        service.RequiresCoach = body.RequiresCoach;
        service.RequiresApproval = body.RequiresApproval;
        service.Price = body.Price;
        service.IsActive = body.IsActive;
    }
}
