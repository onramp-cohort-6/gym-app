using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 join preview (contract "M1 Sign in, gyms and profile"). Stub; <c>POST /gyms/join</c> itself is existing.</summary>
[ApiController]
[Route("api/v1/gyms")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymJoinPreviewStubsController : ControllerBase
{
    /// <summary>Show the gym behind a gym code or member invite code before joining. Rate limited like join. Any signed-in user.</summary>
    [HttpPost("join/preview")]
    [EnableRateLimiting("auth")]
    [Stub]
    [StubErrors("Gym.InvalidJoinCode", "Gym.AlreadyMember")]
    [ProducesResponseType<BaseResponse<JoinPreviewDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<JoinPreviewDto>> Preview([FromBody] JoinPreviewRequest request) =>
        this.StubOk(ProfileSamples.Preview(request.Code));
}
