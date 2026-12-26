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
/// checkin.manage. The check-in QR routes are real (<c>GymCheckInSetupController</c>); regenerating the join code is the existing <c>POST /gyms/mine/join-code/regenerate</c>.
/// </summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
[GymModule(GymModuleTag.M4)]
public sealed class GymCheckInSetupStubsController : ControllerBase
{
    /// <summary>The gym's join code and whether it is active.</summary>
    [HttpGet("join-code")]
    [Stub]
    [ProducesResponseType<BaseResponse<JoinCodeDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<JoinCodeDto>> GetJoinCode() => this.StubOk(new JoinCodeDto(CheckInSamples.JoinCode, true));
}
