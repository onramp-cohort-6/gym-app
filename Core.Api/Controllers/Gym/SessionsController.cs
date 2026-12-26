using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.CancelSession;
using Core.Application.Features.Booking.Commands.CreateSession;
using Core.Application.Features.Booking.Commands.MoveSession;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetSessions;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 the staff timetable (contract "M3 Services and booking"); services.manage.</summary>
[ApiController]
[Route("api/v1/sessions")]
[Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
[GymModule(GymModuleTag.M3)]
public sealed class SessionsController(IMediator mediator) : ControllerBase
{
    /// <summary>Sessions between two gym-local dates (at most 31 days, not paged); filter by service, coach, space and status.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ListResponse<StaffSessionDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(
        [FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to, [FromQuery] Guid? serviceId = null,
        [FromQuery] Guid? coachUserId = null, [FromQuery] Guid? spaceId = null, [FromQuery] SessionStatus? status = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetSessionsQuery(from, to, serviceId, coachUserId, spaceId, status), cancellationToken));

    /// <summary>Create one session, or a weekly series with repeatUntil (4 weeks now, a job adds the rest). Gym-local date and time.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<SessionsCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreateSessionRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateSessionCommand(request), cancellationToken));

    /// <summary>Move one session (date, time, coach, space, capacity); its bookings stay. Optionally notify the booked members.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<BaseResponse<StaffSessionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSessionRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new MoveSessionCommand(id, request), cancellationToken));

    /// <summary>Cancel one session and its bookings; optionally notify the members.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<BaseResponse<SessionCancelledDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelSessionRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CancelSessionCommand(id, request), cancellationToken));
}
