using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M4 the caller's points, history and badges (contract "M4 Points, levels and leaderboards" and "M4 Badges"). Stubs, except points and transactions, which are real (<c>MyPointsController</c>).</summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class MyPointsStubsController : ControllerBase
{
    /// <summary>All 8 badges with my progress and how many I earned. Any member.</summary>
    [HttpGet("badges")]
    [Stub]
    [ProducesResponseType<BaseResponse<BadgesDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<BadgesDto>> GetBadges() =>
        this.StubOk(new BadgesDto(PointsSamples.LaylaBadges.Count(b => b.IsEarned), PointsSamples.LaylaBadges));
}
