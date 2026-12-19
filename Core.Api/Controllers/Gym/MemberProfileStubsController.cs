using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 another member's profile (contract "M1 Staff shortcuts and member profile"). Stub.</summary>
[ApiController]
[Route("api/v1/gyms/mine/members/{userId:guid}/profile")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class MemberProfileStubsController : ControllerBase
{
    /// <summary>A member's profile with level and badges; partners also get the conversation id. Any member.</summary>
    [HttpGet]
    [Stub]
    [StubErrors("Member.NotFound")]
    [ProducesResponseType<BaseResponse<MemberProfileDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MemberProfileDto>> Get(Guid userId) => this.StubOk(PointsSamples.Profile(userId));
}
