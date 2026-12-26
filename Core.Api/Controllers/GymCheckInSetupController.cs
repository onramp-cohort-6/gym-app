using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.CheckIn.Commands.RotateCheckInQr;
using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.CheckIn.Queries.GetCheckInQr;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

/// <summary>
/// M4 the gym's check-in QR for the front desk (contract "M4 Check-in"; no feature key). Needs <c>checkin.manage</c>.
/// The join code routes next to it are still stubs (<c>GymCheckInSetupStubsController</c>).
/// </summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
[GymModule(GymModuleTag.M4)]
public sealed class GymCheckInSetupController(IMediator mediator) : ControllerBase
{
    /// <summary>The current check-in QR token, for the screen at the door.</summary>
    [HttpGet("check-in-qr")]
    [ProducesResponseType<BaseResponse<CheckInQrDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQr(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetCheckInQrQuery(), cancellationToken));

    /// <summary>Replace the QR token; the old one stops working at once.</summary>
    [HttpPost("check-in-qr/rotate")]
    [ProducesResponseType<BaseResponse<CheckInQrDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RotateQr(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new RotateCheckInQrCommand(), cancellationToken));
}
