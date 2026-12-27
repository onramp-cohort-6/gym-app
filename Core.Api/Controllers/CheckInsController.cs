using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.CheckIn.Commands.CreateCheckIn;
using Core.Application.Features.CheckIn.Contracts;

namespace Core.Api.Controllers;

/// <summary>
/// M4 check-in (contract "M4 Check-in", feature key <c>gym.checkIn</c>). Only <c>POST /check-ins</c> is real here; the other
/// check-in routes are still stubs (<c>CheckInsStubsController</c>).
/// </summary>
[ApiController]
[Route("api/v1/check-ins")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class CheckInsController(IMediator mediator) : ControllerBase
{
    /// <summary>Check in with the gym QR and my location; returns the check-in, the week and new badges. Idempotency-Key header. Any member.</summary>
    [HttpPost]
    [Idempotent]
    [ProducesResponseType<BaseResponse<CheckInResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckIn(
        [FromBody] CreateCheckInRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
        CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new CreateCheckInCommand(request.QrToken, request.Latitude, request.Longitude), cancellationToken));
}
