using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 directory listing of the session gym (contract "M1 Gym discovery"). Gym admin only once real. Stubs.</summary>
[ApiController]
[Route("api/v1/gyms/mine/listing")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymListingStubsController : ControllerBase
{
    /// <summary>What the directory shows about this gym and whether it is listed. Gym admin.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<GymListingDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<GymListingDto>> GetListing() => this.StubOk(DirectorySamples.Listing);

    /// <summary>Replace the listing, with the gym-wide opening hours and amenities. Gym admin.</summary>
    [HttpPut]
    [Stub]
    [StubErrors("Listing.Incomplete", "Listing.CityNotAllowed", "Listing.AmenityNotAllowed", "Listing.InvalidHours")]
    [ProducesResponseType<BaseResponse<GymListingDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<GymListingDto>> UpdateListing([FromBody] UpdateGymListingRequest request) =>
        this.StubOk(DirectorySamples.Listing);
}
