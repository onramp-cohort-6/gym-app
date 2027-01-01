using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Ai.Coach;
using Core.Application.Features.Ai.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M11 AI coach (contract "M11 AI coach and AI usage", feature key <c>gym.ai.coach</c>), any active member of the session gym.
/// A plan only holds sessions of this gym's own services. Accepting, declining and booking a plan are #233.
/// </summary>
[ApiController]
[Route("api/v1/coach/plans")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class CoachPlansController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Make a draft plan from this gym's sessions with an AI model that uses tools (at most four calls). The answer has the
    /// disclaimer. 422 <c>Coach.NoMatchingSessions</c>, 429 <c>Coach.RateLimited</c>, 503 <c>Coach.Unavailable</c>.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<CoachPlanDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Create([FromBody] CreateCoachPlanRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateCoachPlanCommand(request), cancellationToken));

    /// <summary>One of my plans. 404 <c>Coach.PlanNotFound</c> (also someone else's).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BaseResponse<CoachPlanDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetCoachPlanQuery(id), cancellationToken));
}
