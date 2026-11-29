using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.AccountLogs.Queries.GetMyLogs;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account/logs")]
[Authorize]
public sealed class AccountLogsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLogs(
        [FromQuery] int activityIndex = 1,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetMyLogsQuery(activityIndex), cancellationToken);
        return this.ToActionResult(result);
    }
}
