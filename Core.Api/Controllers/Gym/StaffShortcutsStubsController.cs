using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 staff home shortcuts (contract "M1 Staff shortcuts and member profile"). Stub.</summary>
[ApiController]
[Route("api/v1/staff/shortcuts")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class StaffShortcutsStubsController : ControllerBase
{
    /// <summary>
    /// Pending bookings, open reservations and today's check-ins. Needs bookings.manage, shop.fulfil or checkin.manage (checked by the
    /// handler); a count is null without its permission.
    /// </summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<StaffShortcutsDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<StaffShortcutsDto>> Get() => this.StubOk(new StaffShortcutsDto(3, 2, 41));
}
