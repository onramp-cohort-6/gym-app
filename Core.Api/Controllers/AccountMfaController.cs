using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.ConfirmMfa;
using Core.Application.Features.Account.Commands.DisableMfa;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.RegenerateRecoveryCodes;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountMfaController(IMediator mediator) : ControllerBase
{
    [HttpPost("mfa/enable")]
    public async Task<IActionResult> EnableMfa(EnableMfaCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("mfa/confirm")]
    public async Task<IActionResult> ConfirmMfa(ConfirmMfaCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("mfa/disable")]
    public async Task<IActionResult> DisableMfa(DisableMfaCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("mfa/recovery-codes/regenerate")]
    public async Task<IActionResult> RegenerateRecoveryCodes(RegenerateRecoveryCodesCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }
}
