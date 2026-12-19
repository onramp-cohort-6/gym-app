using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 spaces and their opening hours (contract "M3 Services and booking"). Stubs; services.manage.</summary>
[ApiController]
[Route("api/v1/spaces")]
[Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
[GymModule(GymModuleTag.M3)]
public sealed class SpacesStubsController : ControllerBase
{
    /// <summary>Every space with its weekly hours.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<SpaceDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<SpaceDto>>> GetSpaces() => this.StubOk(new ListResponse<SpaceDto>(BookingSamples.Spaces));

    /// <summary>Create a space with its hours.</summary>
    [HttpPost]
    [Stub]
    [StubErrors("Space.InvalidHours")]
    [ProducesResponseType<BaseResponse<SpaceDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SpaceDto>> Create([FromBody] SaveSpaceRequest request) =>
        this.StubOk(new SpaceDto(Guid.Parse("6a1d0003-0002-4000-8000-0000000000ff"), request.Name, request.ConcurrentSessions, request.SlotMinutes,
            request.IsActive, request.Hours));

    /// <summary>Update a space; hours replaces the whole set.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [StubErrors("Space.NotFound", "Space.InvalidHours")]
    [ProducesResponseType<BaseResponse<SpaceDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SpaceDto>> Update(Guid id, [FromBody] SaveSpaceRequest request) =>
        this.StubOk(new SpaceDto(id, request.Name, request.ConcurrentSessions, request.SlotMinutes, request.IsActive, request.Hours));
}
