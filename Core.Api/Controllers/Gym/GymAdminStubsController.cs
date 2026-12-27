using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M1 gym administration of the session gym (contract "M1 Gym administration"). Stubs.</summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymAdminStubsController : ControllerBase
{
    /// <summary>Dashboard tiles: members today, check-ins, bookings, overdue dues, open reports, comeback results.</summary>
    [HttpGet("dashboard")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.DashboardAccess)]
    [ProducesResponseType<BaseResponse<GymDashboardDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<GymDashboardDto>> GetDashboard() => this.StubOk(GymAdminSamples.Dashboard);
}
