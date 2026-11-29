using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.UpdateMyNotifications;
using Core.Application.Features.Account.Queries.GetMyNotifications;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountNotificationSettingsController(IMediator mediator) : ControllerBase
{
    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyNotificationsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("notifications")]
    public async Task<IActionResult> UpdateNotifications(UpdateMyNotificationsCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }
}
