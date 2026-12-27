using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.CreateSpace;
using Core.Application.Features.Booking.Commands.UpdateSpace;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetSpaces;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 spaces and their opening hours (contract "M3 Services and booking"); services.manage.</summary>
[ApiController]
[Route("api/v1/spaces")]
[Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
[GymModule(GymModuleTag.M3)]
public sealed class SpacesController(IMediator mediator) : ControllerBase
{
    /// <summary>Every space with its weekly hours.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ListResponse<SpaceDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpaces(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetSpacesQuery(), cancellationToken));

    /// <summary>Create a space with its hours.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<SpaceDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] SaveSpaceRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateSpaceCommand(request), cancellationToken));

    /// <summary>Update a space; hours replaces the whole set.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<BaseResponse<SpaceDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveSpaceRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new UpdateSpaceCommand(id, request), cancellationToken));
}
