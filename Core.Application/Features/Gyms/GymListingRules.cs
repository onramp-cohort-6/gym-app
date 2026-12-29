using Core.Application.Common;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Gyms;

namespace Core.Application.Features.Gyms;

internal static class GymListingRules
{
    /// <summary>Every code must be in the fixed list, matched exactly; duplicates are allowed here and dropped on save.</summary>
    public static Error? CheckAmenities(IReadOnlyList<string> amenities) =>
        amenities.All(code => DirectoryCatalog.Amenities.Any(a => a.Code == code))
            ? null
            : Error.Validation("Listing.AmenityNotAllowed", "Choose amenities from the list.");

    /// <summary>
    /// Each range is on a real weekday and ends after it starts, with at most
    /// <see cref="GymOpeningHours.MaxRangesPerDay"/> a day and no two of one day overlapping (touching is fine).
    /// </summary>
    public static Error? CheckHours(IReadOnlyList<GymOpeningHoursDto> hours)
    {
        if (hours.Any(h => h is null || !Enum.IsDefined(h.DayOfWeek) || h.ClosesAt <= h.OpensAt))
            return InvalidHours;

        foreach (var day in hours.GroupBy(h => h.DayOfWeek))
        {
            var ranges = day.OrderBy(h => h.OpensAt).ToList();
            if (ranges.Count > GymOpeningHours.MaxRangesPerDay || ranges.Zip(ranges.Skip(1)).Any(p => p.Second.OpensAt < p.First.ClosesAt))
                return InvalidHours;
        }

        return null;
    }

    private static Error InvalidHours => Error.Validation("Listing.InvalidHours",
        "Each opening range must end after it starts, at most 3 a day, without overlaps.");
}
