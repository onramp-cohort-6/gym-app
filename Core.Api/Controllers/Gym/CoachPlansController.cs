using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.Ai.Coach;
using Core.Application.Features.Ai.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M11 AI coach (contract "M11 AI coach and AI usage", feature key <c>gym.ai.coach</c>), any active member of the session gym.
/// A plan only holds sessions of this gym's own services. Accepting, declining and booking a plan follow the member's own answer.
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

    /// <summary>Confirm a draft plan. Nothing is booked yet. 404 <c>Coach.PlanNotFound</c>, 409 <c>Coach.PlanNotDraft</c>.</summary>
    [HttpPost("{id:guid}/accept")]
    [ProducesResponseType<BaseResponse<CoachPlanStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Accept(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new AcceptCoachPlanCommand(id), cancellationToken));

    /// <summary>Turn a draft plan down. 404 <c>Coach.PlanNotFound</c>, 409 <c>Coach.PlanNotDraft</c>.</summary>
    [HttpPost("{id:guid}/decline")]
    [ProducesResponseType<BaseResponse<CoachPlanStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Decline(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new DeclineCoachPlanCommand(id), cancellationToken));

    /// <summary>
    /// Book the confirmed items of an accepted plan as the member: each follows its service's approval rule, so it is Requested
    /// or Approved. One result per item (a refused item carries its error code). Idempotency-Key header.
    /// 404 <c>Coach.PlanNotFound</c>, 409 <c>Coach.PlanNotAccepted</c>.
    /// </summary>
    [HttpPost("{id:guid}/bookings")]
    [Idempotent]
    [ProducesResponseType<BaseResponse<CoachBookingsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Book(
        Guid id, [FromBody] CreateCoachBookingsRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateCoachBookingsCommand(id, request), cancellationToken));
}
