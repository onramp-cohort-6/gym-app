using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Chat.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M8 ending a partnership (contract "M8 Train together"). Stub.</summary>
[ApiController]
[Route("api/v1/partnerships")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class PartnershipsStubsController : ControllerBase
{
    /// <summary>End a partnership; the chat becomes read-only. Either partner, alone (checked by the handler).</summary>
    [HttpPost("{id:guid}/end")]
    [Stub]
    [StubErrors("Partner.PartnershipNotFound", "Partner.AlreadyEnded")]
    [ProducesResponseType<BaseResponse<PartnershipEndedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PartnershipEndedDto>> End(Guid id) =>
        this.StubOk(new PartnershipEndedDto(id, PartnershipStatus.Ended, GymSamples.Now));
}
