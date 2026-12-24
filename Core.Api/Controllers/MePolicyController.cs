using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Application.Features.Policy.Queries.GetMyPolicy;

namespace Core.Api.Controllers;

/// <summary>What the caller can use right now (capabilities + MFA channels). A UI hint — the API gate is the truth.</summary>
[ApiController]
[Route("api/v1/me/policy")]
[Authorize]
public sealed class MePolicyController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<BaseResponse<MyPolicyResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyPolicyQuery(), cancellationToken);
        return this.ToActionResult(result);
    }
}
