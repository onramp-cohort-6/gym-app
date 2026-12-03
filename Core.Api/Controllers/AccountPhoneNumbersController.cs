using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.AddPhoneNumber;
using Core.Application.Features.Account.Commands.ConfirmPhoneNumber;
using Core.Application.Features.Account.Commands.DeletePhoneNumber;
using Core.Application.Features.Account.Commands.SendPhoneVerificationCode;
using Core.Application.Features.Account.Commands.UpdatePhoneNumber;
using Core.Application.Features.Account.Queries.GetMyPhoneNumbers;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountPhoneNumbersController(IMediator mediator) : ControllerBase
{
    [HttpGet("phone-numbers")]
    public async Task<IActionResult> GetPhoneNumbers(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyPhoneNumbersQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("phone-numbers")]
    public async Task<IActionResult> AddPhoneNumber(AddPhoneNumberCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("phone-numbers/{phoneNumberId:guid}")]
    public async Task<IActionResult> UpdatePhoneNumber(Guid phoneNumberId, UpdatePhoneNumberCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { PhoneNumberId = phoneNumberId }, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Texts a confirmation code to the number. 403 <c>Feature.Disabled</c> while the SMS service is inactive.</summary>
    [HttpPost("phone-numbers/{phoneNumberId:guid}/send-code")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> SendPhoneCode(Guid phoneNumberId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SendPhoneVerificationCodeCommand(phoneNumberId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Confirms the number with the code that was texted to it. Body: <c>{ "code": "123456" }</c>.</summary>
    [HttpPost("phone-numbers/{phoneNumberId:guid}/confirm")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ConfirmPhoneNumber(Guid phoneNumberId, ConfirmPhoneNumberCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { PhoneNumberId = phoneNumberId }, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("phone-numbers/{phoneNumberId:guid}")]
    public async Task<IActionResult> DeletePhoneNumber(Guid phoneNumberId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeletePhoneNumberCommand(phoneNumberId), cancellationToken);
        return this.ToActionResult(result);
    }
}
