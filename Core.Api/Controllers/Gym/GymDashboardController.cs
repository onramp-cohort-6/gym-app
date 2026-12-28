using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymDashboard;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 dashboard of the session gym (contract "M1 Gym administration").</summary>
[ApiController]
[Route("api/v1/gyms/mine/dashboard")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymDashboardController(IMediator mediator) : ControllerBase
{
    /// <summary>Dashboard tiles: members today, check-ins, bookings, overdue dues, open reports, comeback results.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Policies.DashboardAccess)]
    [ProducesResponseType<BaseResponse<GymDashboardDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetGymDashboardQuery(), cancellationToken);
        return this.ToActionResult(result);
    }
}
