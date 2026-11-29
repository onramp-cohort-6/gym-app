using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.AddAddress;
using Core.Application.Features.Account.Commands.DeleteAddress;
using Core.Application.Features.Account.Commands.UpdateAddress;
using Core.Application.Features.Account.Queries.GetMyAddresses;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountAddressesController(IMediator mediator) : ControllerBase
{
    [HttpGet("addresses")]
    public async Task<IActionResult> GetAddresses(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyAddressesQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("addresses")]
    public async Task<IActionResult> AddAddress(AddAddressCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("addresses/{addressId:guid}")]
    public async Task<IActionResult> UpdateAddress(Guid addressId, UpdateAddressCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { AddressId = addressId }, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("addresses/{addressId:guid}")]
    public async Task<IActionResult> DeleteAddress(Guid addressId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteAddressCommand(addressId), cancellationToken);
        return this.ToActionResult(result);
    }
}
