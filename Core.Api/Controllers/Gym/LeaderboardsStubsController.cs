using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Points.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M4 leaderboards (contract "M4 Points, levels and leaderboards"). Stub.</summary>
[ApiController]
[Route("api/v1/leaderboards")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class LeaderboardsStubsController : ControllerBase
{
    /// <summary>Top 10 for this month or all time, and my rank (hidden members are left out). Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<LeaderboardDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<LeaderboardDto>> Get([FromQuery] LeaderboardPeriod period = LeaderboardPeriod.Month) =>
        this.StubOk(PointsSamples.Leaderboard(period));
}
