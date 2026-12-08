using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Application.Features.Gyms.Commands.JoinGymByCode;
using Core.Application.Features.Gyms.Commands.RegenerateJoinCode;

namespace Core.Api.Controllers;

/// <summary>Gym endpoints: joining with a code and managing the code. Authorization is checked in the handlers.</summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class GymsController(IMediator mediator) : ControllerBase
{
    /// <summary>Join a gym with its join code. Rate limited like the auth endpoints; a wrong code is a generic 404.</summary>
    [HttpPost("join")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Join([FromBody] JoinGymByCodeCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>New join code for the session gym (gym admin). The old code stops working at once.</summary>
    [HttpPost("mine/join-code/regenerate")]
    public async Task<IActionResult> RegenerateJoinCode(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RegenerateJoinCodeCommand(), cancellationToken);
        return this.ToActionResult(result);
    }
}
