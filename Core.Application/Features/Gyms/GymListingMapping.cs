using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Application.Features.Gyms;

internal static class GymListingMapping
{
    /// <summary>Hours are ordered by weekday (Sunday first) then opening time, amenities as in the fixed list.</summary>
    public static GymListingDto ToDto(Workspace gym, GymSettings s, IEnumerable<GymOpeningHours> hours, IReadOnlyCollection<string> amenities) => new(
        s.IsListed, string.IsNullOrWhiteSpace(gym.DisplayName) ? gym.Name : gym.DisplayName, gym.LogoUrl, s.Description,
        s.City, s.Area, s.Address, s.Latitude, s.Longitude, s.Phone, s.ShowPhone,
        hours.OrderBy(h => h.DayOfWeek).ThenBy(h => h.OpensAt).Select(h => new GymOpeningHoursDto(h.DayOfWeek, h.OpensAt, h.ClosesAt)).ToList(),
        // A stored code that left the list is still returned, after the known ones.
        amenities.OrderBy(Position).ThenBy(code => code, StringComparer.Ordinal).ToList());

    private static int Position(string code)
    {
        for (var i = 0; i < DirectoryCatalog.Amenities.Count; i++)
        {
            if (DirectoryCatalog.Amenities[i].Code == code)
                return i;
        }

        return int.MaxValue;
    }
}
