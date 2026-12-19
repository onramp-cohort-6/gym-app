using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.CheckIn.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M4 the gym's check-in QR and join code for the front desk (contract "M4 Check-in"; these have no feature key). Stubs;
/// checkin.manage. Regenerating the join code is the existing <c>POST /gyms/mine/join-code/regenerate</c>.
/// </summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
[GymModule(GymModuleTag.M4)]
public sealed class GymCheckInSetupStubsController : ControllerBase
{
    /// <summary>The current check-in QR token, for the screen at the door.</summary>
    [HttpGet("check-in-qr")]
    [Stub]
    [ProducesResponseType<BaseResponse<CheckInQrDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CheckInQrDto>> GetQr() => this.StubOk(new CheckInQrDto(CheckInSamples.QrToken, GymSamples.GymName));

    /// <summary>Replace the QR token; the old one stops working at once.</summary>
    [HttpPost("check-in-qr/rotate")]
    [Stub]
    [ProducesResponseType<BaseResponse<CheckInQrDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CheckInQrDto>> RotateQr() => this.StubOk(new CheckInQrDto(CheckInSamples.RotatedQrToken, GymSamples.GymName));

    /// <summary>The gym's join code and whether it is active.</summary>
    [HttpGet("join-code")]
    [Stub]
    [ProducesResponseType<BaseResponse<JoinCodeDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<JoinCodeDto>> GetJoinCode() => this.StubOk(new JoinCodeDto(CheckInSamples.JoinCode, true));
}
