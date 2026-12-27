using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.RateLimiting;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.PreviewJoin;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 join preview (contract "M1 Sign in, gyms and profile"). <c>POST /gyms/join</c> itself lives in <c>GymsController</c>.</summary>
[ApiController]
[Route("api/v1/gyms")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymJoinPreviewController(IMediator mediator) : ControllerBase
{
    /// <summary>Show the gym behind a gym code before joining. Writes nothing. Any signed-in user; 10 a minute per user.</summary>
    [HttpPost("join/preview")]
    [EnableRateLimiting(JoinRateLimits.PreviewPolicy)]
    [ProducesResponseType<BaseResponse<JoinPreviewDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview([FromBody] JoinPreviewRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new PreviewJoinQuery(request.Code), cancellationToken);
        return this.ToActionResult(result);
    }
}
