using Core.Application.Common.Cqrs;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Application.Features.Gyms.Commands.UpdateGymListing;

/// <summary>
/// Replaces the directory listing of the session gym (<c>PUT /gyms/mine/listing</c>). Platform admin or an Admin-level
/// member. A missing <c>isListed</c> or <c>showPhone</c> is a 422 and changes nothing. The city is a code of the fixed
/// list (422 <c>Listing.CityNotAllowed</c>); listing needs city, address and map location (422 <c>Listing.Incomplete</c>).
/// Opening hours and amenities replace the stored sets (422 <c>Listing.InvalidHours</c>,
/// <c>Listing.AmenityNotAllowed</c>); a missing array is a 422.
/// </summary>
public sealed record UpdateGymListingCommand(UpdateGymListingRequest Listing) : ICommand<GymListingDto>;
