using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M4 a member's points for staff (contract "M4 Points, levels and leaderboards"). Stubs; points.adjust.</summary>
[ApiController]
[Route("api/v1/gyms/mine/members/{userId:guid}/points")]
[Authorize(Policy = PermissionCatalog.Policies.PointsAdjust)]
[GymModule(GymModuleTag.M4)]
public sealed class MemberPointsStubsController : ControllerBase
{
    /// <summary>A member's balance, lifetime points, level and a cursor page of transactions.</summary>
    [HttpGet]
    [Stub]
    [StubErrors("Member.NotFound")]
    [ProducesResponseType<BaseResponse<MemberPointsDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MemberPointsDto>> Get(Guid userId, [FromQuery] string? cursor = null, [FromQuery] int? take = null)
    {
        var (balance, lifetime) = PointsSamples.Totals(userId);
        return this.StubOk(new MemberPointsDto(balance, lifetime, PointsSamples.LevelFor(lifetime).Name,
            StubPaging.Cursor(PointsSamples.LaylaTransactions, cursor, take)));
    }

    /// <summary>Add or remove points with a reason (saved as the transaction note). Idempotency-Key header.</summary>
    [HttpPost("adjustments")]
    [Stub]
    [Idempotent]
    [StubErrors("Member.NotFound", "Points.InsufficientBalance")]
    [ProducesResponseType<BaseResponse<PointsAdjustmentDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PointsAdjustmentDto>> Adjust(
        Guid userId, [FromBody] PointsAdjustmentRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey) =>
        this.StubOk(new PointsAdjustmentDto(Guid.Parse("6a1d0004-0002-4000-8000-0000000000ff"), PointsSamples.Totals(userId).Balance + request.Points));
}
