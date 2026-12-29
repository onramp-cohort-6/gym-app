using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Points.Contracts;
using Core.Application.Features.Points.Queries.GetLeaderboard;

namespace Core.Api.Controllers;

/// <summary>M4 leaderboards (contract "M4 Points, levels and leaderboards", feature key <c>gym.checkIn</c>). Any member.</summary>
[ApiController]
[Route("api/v1/leaderboards")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class LeaderboardsController(IMediator mediator) : ControllerBase
{
    /// <summary>Top 10 for this gym-local month or all time, and my place. Staff, former and opted-out members are left out.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<LeaderboardDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get([FromQuery] LeaderboardPeriod period = LeaderboardPeriod.Month, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetLeaderboardQuery(period), cancellationToken));
}
