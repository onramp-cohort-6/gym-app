using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.Points.Admin;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

/// <summary>M4 a member's points for staff (contract "M4 Points, levels and leaderboards", <c>points.adjust</c>).</summary>
[ApiController]
[Route("api/v1/gyms/mine/members/{userId:guid}/points")]
[Authorize(Policy = PermissionCatalog.Policies.PointsAdjust)]
[GymModule(GymModuleTag.M4)]
public sealed class GymMemberPointsController(IMediator mediator) : ControllerBase
{
    /// <summary>A member's balance, lifetime points, level and a cursor page of transactions.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<MemberPointsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid userId, [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetMemberPointsQuery(userId, cursor, take), cancellationToken));

    /// <summary>Add or remove points with a reason (saved as the transaction note). Idempotency-Key header.</summary>
    [HttpPost("adjustments")]
    [Idempotent]
    [ProducesResponseType<BaseResponse<PointsAdjustmentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Adjust(
        Guid userId, [FromBody] PointsAdjustmentRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new AdjustMemberPointsCommand(userId, request.Points, request.Reason, idempotencyKey), cancellationToken));
}
