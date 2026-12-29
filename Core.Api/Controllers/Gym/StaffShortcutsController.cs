using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetStaffShortcuts;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 staff home shortcuts (contract "M1 Staff shortcuts and member profile").</summary>
[ApiController]
[Route("api/v1/staff/shortcuts")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class StaffShortcutsController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Pending bookings, open reservations, today's check-ins and waiting join requests. Needs bookings.manage, shop.fulfil or
    /// checkin.manage (checked by the handler); a count is null without its permission.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<StaffShortcutsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetStaffShortcutsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }
}
