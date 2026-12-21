using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Application.Features.Profile.Commands.ChangeEmail;
using Core.Application.Features.Profile.Commands.ChangePassword;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public sealed class UserCredentialsController(IMediator mediator) : ControllerBase
{
    [HttpPost("me/change-password")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("me/email")]
    public async Task<IActionResult> ChangeEmail(ChangeEmailCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }
}
