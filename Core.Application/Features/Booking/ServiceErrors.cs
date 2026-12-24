using Core.Application.Common;

namespace Core.Application.Features.Booking;

internal static class ServiceErrors
{
    /// <summary>Unknown, another gym's, or switched off for a caller without <c>services.manage</c>.</summary>
    public static readonly Error NotFound = Error.NotFound("Service.NotFound", "Service not found.");
}
