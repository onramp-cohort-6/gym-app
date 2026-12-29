using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Core.Application.Features.Points.Queries.GetMyBadges;
using Core.Application.Features.Points.Queries.GetMyPoints;
using Core.Application.Features.Points.Queries.GetMyPointTransactions;

namespace Core.Api.Controllers;

/// <summary>
/// M4 the caller's points and history (contract "M4 Points, levels and leaderboards", feature key <c>gym.checkIn</c>).
/// The badges route (<c>GET /me/badges</c>) is real too.
/// </summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class MyPointsController(IMediator mediator) : ControllerBase
{
    /// <summary>Balance, level and next level, streak, this week's visits and bonuses, and any double-points window now. Any member.</summary>
    [HttpGet("points")]
    [ProducesResponseType<BaseResponse<PointsSummaryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPoints(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetMyPointsQuery(), cancellationToken));

    /// <summary>All 8 badges with my progress and how many I earned. Any member.</summary>
    [HttpGet("badges")]
    [ProducesResponseType<BaseResponse<BadgesDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBadges(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetMyBadgesQuery(), cancellationToken));

    /// <summary>Cursor page of my points movements, newest first; filter earned or spent. Any member.</summary>
    [HttpGet("points/transactions")]
    [ProducesResponseType<BaseResponse<CursorPage<PointTransactionDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] PointDirection? direction = null, [FromQuery] string? cursor = null, [FromQuery] int? take = null,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetMyPointTransactionsQuery(direction, cursor, take), cancellationToken));
}
