using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.ConfirmMfa;
using Core.Application.Features.Account.Commands.DisableMfa;
using Core.Application.Features.Account.Commands.EnableMfa;
using Core.Application.Features.Account.Commands.RegenerateRecoveryCodes;
using Core.Application.Features.Account.Queries.GetMyMfaStatus;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountMfaController(IMediator mediator) : ControllerBase
{
    [HttpGet("mfa")]
    public async Task<IActionResult> GetMfaStatus(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyMfaStatusQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("mfa/enable")]
    public async Task<IActionResult> EnableMfa(EnableMfaCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("mfa/confirm")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ConfirmMfa(ConfirmMfaCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("mfa/disable")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> DisableMfa(DisableMfaCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("mfa/recovery-codes/regenerate")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> RegenerateRecoveryCodes(RegenerateRecoveryCodesCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }
}
