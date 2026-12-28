using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Commands.UpdateGymListing;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymListing;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 directory listing of the session gym (contract "M1 Gym discovery"). The handlers check the gym admin.</summary>
[ApiController]
[Route("api/v1/gyms/mine/listing")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymListingController(IMediator mediator) : ControllerBase
{
    /// <summary>What the directory shows about this gym and whether it is listed. Gym admin.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<GymListingDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetListing(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetGymListingQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Replace the listing. Listing needs city, address and map location (422 <c>Listing.Incomplete</c>); the city is a
    /// code of the fixed list (422 <c>Listing.CityNotAllowed</c>), as is each amenity (422
    /// <c>Listing.AmenityNotAllowed</c>). Opening hours are gym-local, at most 3 ranges a day that end after they start
    /// and do not overlap (422 <c>Listing.InvalidHours</c>); both arrays replace what is stored. Gym admin.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<BaseResponse<GymListingDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateListing([FromBody] UpdateGymListingRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateGymListingCommand(request), cancellationToken);
        return this.ToActionResult(result);
    }
}
