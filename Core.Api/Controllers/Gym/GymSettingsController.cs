using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Commands.UpdateGymSettings;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymSettings;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 gym settings of the session gym (contract "M1 Gym administration"). The handlers check the gym admin.</summary>
[ApiController]
[Route("api/v1/gyms/mine/settings")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymSettingsController(IMediator mediator) : ControllerBase
{
    /// <summary>Gym settings: address, phone, description, location, check-in radius, the booking and partner windows and whether a join needs approval. Gym admin.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<GymSettingsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetGymSettingsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>
    /// Update the gym settings; radius 25 to 1000 m (422 <c>GymSettings.RadiusOutOfRange</c>). A missing
    /// <c>joinRequiresApproval</c> is a 422 and changes nothing. Gym admin.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<BaseResponse<GymSettingsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateGymSettingsRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateGymSettingsCommand(request), cancellationToken);
        return this.ToActionResult(result);
    }
}
