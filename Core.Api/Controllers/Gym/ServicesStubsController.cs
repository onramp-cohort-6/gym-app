using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetServiceSessions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M3 the sessions of a service (contract "M3 Services and booking", feature key <c>gym.services</c>). The name stays from the stub
/// so the generated clients keep their operation names.
/// </summary>
[ApiController]
[Route("api/v1/services")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class ServicesStubsController(IMediator mediator) : ControllerBase
{
    /// <summary>Sessions of a service between two gym-local dates (at most 31 days, not paged), with my booking. Any member.</summary>
    [HttpGet("{id:guid}/sessions")]
    [ProducesResponseType<BaseResponse<ListResponse<ServiceSessionDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(
        Guid id, [FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to, [FromQuery] Guid? coachUserId = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetServiceSessionsQuery(id, from, to, coachUserId), cancellationToken));
}
