using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Application.Features.Account.Commands.RevokeOtherSessions;
using Core.Application.Features.Account.Commands.RevokeSession;
using Core.Application.Features.Account.Queries.GetMySessions;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountSessionsController(IMediator mediator) : ControllerBase
{
    [HttpGet("sessions")]
    [ProducesResponseType<BaseResponse<IReadOnlyList<SessionResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMySessionsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("sessions/others")]
    public async Task<IActionResult> RevokeOtherSessions(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RevokeOtherSessionsCommand(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("sessions/{sessionId:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeSession(Guid sessionId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RevokeSessionCommand(sessionId), cancellationToken);
        return this.ToActionResult(result);
    }
}
