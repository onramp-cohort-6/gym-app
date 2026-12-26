using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms;

internal static class GymSettingsMapping
{
    public static GymSettingsDto ToDto(GymSettings s) => new(
        s.Address, s.Phone, s.Description, s.Latitude, s.Longitude, s.CheckInRadiusMeters, s.BookingCancelWindowHours,
        s.PartnerRequestExpiryDays, s.DeclineWaitDays, s.JoinRequiresApproval);
}
