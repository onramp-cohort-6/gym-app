using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Booking.Commands.CancelSessionSeries;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 weekly session series (contract "M3 Services and booking"); services.manage.</summary>
[ApiController]
[Route("api/v1/session-series")]
[Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
[GymModule(GymModuleTag.M3)]
public sealed class SessionSeriesController(IMediator mediator) : ControllerBase
{
    /// <summary>Cancel every future session of a series; optionally notify the booked members.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<BaseResponse<SeriesCancelledDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelSessionRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CancelSessionSeriesCommand(id, request), cancellationToken));
}
