using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Ai.Contracts;
using Core.Application.Features.Ai.Usage.GetAiUsage;

namespace Core.Api.Controllers.Gym;

/// <summary>M11 AI usage of the session gym (contract "M11 AI coach and AI usage"). The handler checks the gym admin.</summary>
[ApiController]
[Route("api/v1/ai-usage")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class AiUsageController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Totals and one item per gym-local day and feature (requests, tokens, cost in USD) for the gym-local dates
    /// <c>from</c> to <c>to</c>, both inclusive and required, at most 92 days. Gym admin (403 <c>Workspace.NotAdmin</c>).
    /// </summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<AiUsageDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAiUsage([FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetAiUsageQuery(from, to), cancellationToken));
}
