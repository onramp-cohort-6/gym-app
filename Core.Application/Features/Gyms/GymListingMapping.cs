using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms;

internal static class GymListingMapping
{
    // Opening hours and amenities have no storage until M1.21-C (#605): always empty, and the write refuses any.
    public static GymListingDto ToDto(Workspace gym, GymSettings s) => new(
        s.IsListed, string.IsNullOrWhiteSpace(gym.DisplayName) ? gym.Name : gym.DisplayName, gym.LogoUrl, s.Description,
        s.City, s.Area, s.Address, s.Latitude, s.Longitude, s.Phone, s.ShowPhone, [], []);
}
