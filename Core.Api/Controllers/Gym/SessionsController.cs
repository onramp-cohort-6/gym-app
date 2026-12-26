using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Commands.CreateSession;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 the staff timetable (create) (contract "M3 Services and booking"); services.manage.</summary>
[ApiController]
[Route("api/v1/sessions")]
[Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
[GymModule(GymModuleTag.M3)]
public sealed class SessionsController(IMediator mediator) : ControllerBase
{
    /// <summary>Create one session, or a weekly series with repeatUntil (4 weeks now, a job adds the rest). Gym-local date and time.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<SessionsCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreateSessionRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateSessionCommand(request), cancellationToken));
}
