using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M4 the caller's points, history and badges (contract "M4 Points, levels and leaderboards" and "M4 Badges"). Stubs.</summary>
[ApiController]
[Route("api/v1/me")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class MyPointsStubsController : ControllerBase
{
    /// <summary>Balance, level and next level, streak, this week's visits and bonuses, and any double-points window now. Any member.</summary>
    [HttpGet("points")]
    [Stub]
    [ProducesResponseType<BaseResponse<PointsSummaryDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PointsSummaryDto>> GetPoints() => this.StubOk(PointsSamples.LaylaSummary);

    /// <summary>Cursor page of my points movements, newest first; filter earned or spent. Any member.</summary>
    [HttpGet("points/transactions")]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<PointTransactionDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<PointTransactionDto>>> GetTransactions(
        [FromQuery] PointDirection? direction = null, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(PointsSamples.LaylaTransactions
            .Where(t => direction is null || (direction == PointDirection.Earned ? t.Points > 0 : t.Points < 0)).ToList(), cursor, take));

    /// <summary>All 8 badges with my progress and how many I earned. Any member.</summary>
    [HttpGet("badges")]
    [Stub]
    [ProducesResponseType<BaseResponse<BadgesDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<BadgesDto>> GetBadges() =>
        this.StubOk(new BadgesDto(PointsSamples.LaylaBadges.Count(b => b.IsEarned), PointsSamples.LaylaBadges));
}
