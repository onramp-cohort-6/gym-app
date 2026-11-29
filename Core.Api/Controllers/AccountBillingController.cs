using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Queries.GetMyBilling;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountBillingController(IMediator mediator) : ControllerBase
{
    [HttpGet("billing")]
    public async Task<IActionResult> GetBilling(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyBillingQuery(), cancellationToken);
        return this.ToActionResult(result);
    }
}
