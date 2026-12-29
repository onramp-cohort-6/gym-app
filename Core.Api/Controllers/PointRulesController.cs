using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Admin;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

/// <summary>M4 the gym's point rules and double-points windows (contract "M4 Points, levels and leaderboards", <c>points.rules.manage</c>).</summary>
[ApiController]
[Route("api/v1")]
[Authorize(Policy = PermissionCatalog.Policies.PointsRulesManage)]
[GymModule(GymModuleTag.M4)]
public sealed class PointRulesController(IMediator mediator) : ControllerBase
{
    /// <summary>Every point rule with its points and switch.</summary>
    [HttpGet("point-rules")]
    [ProducesResponseType<BaseResponse<ListResponse<PointRuleDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRules(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetPointRulesQuery(), cancellationToken));

    /// <summary>Change a rule's points or switch it on or off; a rule that is off stops earning at once.</summary>
    [HttpPut("point-rules/{code}")]
    [ProducesResponseType<BaseResponse<PointRuleDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateRule(string code, [FromBody] UpdatePointRuleRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new UpdatePointRuleCommand(code, request.Points, request.IsEnabled), cancellationToken));

    /// <summary>Every double-points window.</summary>
    [HttpGet("double-points-windows")]
    [ProducesResponseType<BaseResponse<ListResponse<DoublePointsWindowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWindows(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetDoublePointsWindowsQuery(), cancellationToken));

    /// <summary>Create a window; windows may not overlap.</summary>
    [HttpPost("double-points-windows")]
    [ProducesResponseType<BaseResponse<DoublePointsWindowDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateWindow([FromBody] SaveDoublePointsWindowRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new CreateDoublePointsWindowCommand(request.Name, request.StartsAt, request.EndsAt, request.Multiplier), cancellationToken));

    /// <summary>Update a window.</summary>
    [HttpPut("double-points-windows/{id:guid}")]
    [ProducesResponseType<BaseResponse<DoublePointsWindowDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateWindow(Guid id, [FromBody] SaveDoublePointsWindowRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new UpdateDoublePointsWindowCommand(id, request.Name, request.StartsAt, request.EndsAt, request.Multiplier), cancellationToken));

    /// <summary>Delete a window.</summary>
    [HttpDelete("double-points-windows/{id:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteWindow(Guid id, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new DeleteDoublePointsWindowCommand(id), cancellationToken));
}
