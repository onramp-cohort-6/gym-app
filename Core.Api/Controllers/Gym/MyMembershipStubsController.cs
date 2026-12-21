using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Memberships.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M2 the caller's own membership (contract "M2 Memberships and accounting"). Stub.</summary>
[ApiController]
[Route("api/v1/me/membership")]
[Authorize]
[GymModule(GymModuleTag.M2)]
public sealed class MyMembershipStubsController : ControllerBase
{
    /// <summary>Current plan, end date, open dues and recent receipts of the calling member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<MyMembershipDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MyMembershipDto>> Get() =>
        this.StubOk(new MyMembershipDto(MembershipSamples.LaylaYearly, [], [MembershipSamples.Summary(MembershipSamples.LaylaPayment)]));
}
