using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.CreateService;
using Core.Application.Features.Booking.Commands.UpdateService;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetService;
using Core.Application.Features.Booking.Queries.GetServiceSessions;
using Core.Application.Features.Booking.Queries.GetServices;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 services (contract "M3 Services and booking", feature key <c>gym.services</c>).</summary>
[ApiController]
[Route("api/v1/services")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class ServicesController(IMediator mediator) : ControllerBase
{
    /// <summary>Cursor page of services with coaches and the next session; services.manage also sees inactive ones. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<CursorPage<ServiceListItemDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetServices(
        [FromQuery] ServiceKind? kind = null, [FromQuery] DateOnly? date = null, [FromQuery] string? cursor = null,
        [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetServicesQuery(kind, date, cursor, take), cancellationToken));

    /// <summary>One service: the list fields plus capacity, space and coaches with their titles. Any member.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BaseResponse<ServiceDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetService(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetServiceQuery(id), cancellationToken));

    /// <summary>Sessions of a service between two gym-local dates (at most 31 days, not paged), with my booking. Any member.</summary>
    [HttpGet("{id:guid}/sessions")]
    [ProducesResponseType<BaseResponse<ListResponse<ServiceSessionDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(
        Guid id, [FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to, [FromQuery] Guid? coachUserId = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetServiceSessionsQuery(id, from, to, coachUserId), cancellationToken));

    /// <summary>Create a service.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
    [ProducesResponseType<BaseResponse<ServiceDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] SaveServiceRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateServiceCommand(request), cancellationToken));

    /// <summary>Update a service; it is switched off with isActive, never deleted.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
    [ProducesResponseType<BaseResponse<ServiceDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveServiceRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new UpdateServiceCommand(id, request), cancellationToken));
}
