using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.RegisterPushDevice;
using Core.Application.Features.Account.Commands.RemovePushDevice;
using Core.Application.Features.Account.Commands.SendTestPush;
using Core.Application.Features.Account.Queries.GetMyPushDevices;

namespace Core.Api.Controllers;

/// <summary>The caller's own push devices (Plan.md Phase 7). The device token is never returned.</summary>
[ApiController]
[Route("api/v1/account/push-devices")]
[Authorize]
public sealed class AccountPushDevicesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPushDevices(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyPushDevicesQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> RegisterPushDevice(RegisterPushDeviceCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{deviceId:guid}")]
    public async Task<IActionResult> RemovePushDevice(Guid deviceId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RemovePushDeviceCommand(deviceId), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("test")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> SendTestPush(SendTestPushCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }
}
