using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M8 the caller's partnerships (contract "M8 Train together"). Stub.</summary>
[ApiController]
[Route("api/v1/me/partnerships")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class MyPartnershipsStubsController : ControllerBase
{
    /// <summary>My partnerships, active and ended, each with its chat; a member can have several active ones. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<PartnershipDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<PartnershipDto>>> Get() =>
        this.StubOk(new ListResponse<PartnershipDto>(TrainTogetherSamples.Partnerships));
}
