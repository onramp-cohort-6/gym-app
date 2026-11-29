using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.CorrectEmail;
using Core.Application.Features.Account.Commands.DeactivateAccount;
using Core.Application.Features.Account.Commands.ResendEmailVerification;
using Core.Application.Features.Account.Commands.VerifyEmailCode;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountLifecycleController(IMediator mediator) : ControllerBase
{
    [HttpPost("email/resend-verification")]
    public async Task<IActionResult> ResendEmailVerification(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ResendEmailVerificationCommand(), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Confirms the caller's email with the 6-digit code from the verification email.</summary>
    [HttpPost("email/verify")]
    public async Task<IActionResult> VerifyEmailCode(VerifyEmailCodeCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Replaces a still-unverified email (typo) and sends a new code to the new address.</summary>
    [HttpPut("email/correct")]
    public async Task<IActionResult> CorrectEmail(CorrectEmailCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("deactivate")]
    public async Task<IActionResult> Deactivate(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeactivateAccountCommand(), cancellationToken);
        return this.ToActionResult(result);
    }
}
