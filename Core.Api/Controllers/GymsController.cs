using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.RateLimiting;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.RegenerateJoinCode;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Api.Controllers;

/// <summary>Gym endpoints: joining with a code and managing the code. Authorization is checked in the handlers.</summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class GymsController(IMediator mediator) : ControllerBase
{
    /// <summary>Join a gym with its join code; answers the gym and the status (Pending while the gym needs approval). Rate limited, 5 a minute per user; a wrong code is a generic 404.</summary>
    [HttpPost("join")]
    [EnableRateLimiting(JoinRateLimits.JoinPolicy)]
    [ProducesResponseType<BaseResponse<JoinGymResult>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Join([FromBody] JoinGymByCodeCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>New join code for the session gym (gym admin). The old code stops working at once.</summary>
    [HttpPost("mine/join-code/regenerate")]
    [ProducesResponseType<BaseResponse<JoinCodeDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RegenerateJoinCode(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RegenerateJoinCodeCommand(), cancellationToken);
        return this.ToActionResult(result);
    }
}
