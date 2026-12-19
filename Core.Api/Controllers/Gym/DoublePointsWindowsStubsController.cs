using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M4 double-points windows (contract "M4 Points, levels and leaderboards"). Stubs; points.rules.manage.</summary>
[ApiController]
[Route("api/v1/double-points-windows")]
[Authorize(Policy = PermissionCatalog.Policies.PointsRulesManage)]
[GymModule(GymModuleTag.M4)]
public sealed class DoublePointsWindowsStubsController : ControllerBase
{
    /// <summary>Every double-points window.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<DoublePointsWindowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<DoublePointsWindowDto>>> GetWindows() =>
        this.StubOk(new ListResponse<DoublePointsWindowDto>(PointsSamples.Windows));

    /// <summary>Create a window; windows may not overlap.</summary>
    [HttpPost]
    [Stub]
    [StubErrors("DoublePoints.Overlaps")]
    [ProducesResponseType<BaseResponse<DoublePointsWindowDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<DoublePointsWindowDto>> Create([FromBody] SaveDoublePointsWindowRequest request) =>
        this.StubOk(new DoublePointsWindowDto(Guid.Parse("6a1d0004-0003-4000-8000-0000000000ff"), request.Name, request.StartsAt, request.EndsAt,
            request.Multiplier));

    /// <summary>Update a window.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [StubErrors("DoublePoints.NotFound", "DoublePoints.Overlaps")]
    [ProducesResponseType<BaseResponse<DoublePointsWindowDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<DoublePointsWindowDto>> Update(Guid id, [FromBody] SaveDoublePointsWindowRequest request) =>
        this.StubOk(new DoublePointsWindowDto(id, request.Name, request.StartsAt, request.EndsAt, request.Multiplier));

    /// <summary>Delete a window.</summary>
    [HttpDelete("{id:guid}")]
    [Stub]
    [StubErrors("DoublePoints.NotFound")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Delete(Guid id) => this.StubOk();
}
