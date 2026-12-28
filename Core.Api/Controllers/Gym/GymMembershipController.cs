using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Commands.LeaveGym;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 leaving the session gym (contract "M1 Sign in, gyms and profile"). Any member of the gym.</summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymMembershipController(IMediator mediator) : ControllerBase
{
    /// <summary>Leave the session gym, optionally hiding my posts, comments and chat messages; the last gym can be left too.</summary>
    [HttpPost("leave")]
    [ProducesResponseType<BaseResponse<LeaveGymDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Leave([FromBody] LeaveGymRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new LeaveGymCommand(request.HideMyContent), cancellationToken);
        return this.ToActionResult(result);
    }
}
