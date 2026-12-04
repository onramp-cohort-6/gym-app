using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Application.Features.Notifications.Commands.DeleteSentNotification;
using Core.Application.Features.Notifications.Commands.SendNotification;
using Core.Application.Features.Notifications.Queries.GetSentNotificationById;
using Core.Application.Features.Notifications.Queries.GetSentNotifications;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsAdminController(IMediator mediator) : ControllerBase
{
    [HttpPost("send")]
    [EnableRateLimiting("outbound-send")]
    [Authorize(Policy = PermissionCatalog.Policies.NotificationsManage)]
    public async Task<IActionResult> Send(SendNotificationCommand command, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("sent")]
    [Authorize(Policy = PermissionCatalog.Policies.NotificationsManage)]
    public async Task<IActionResult> GetSent(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetSentNotificationsQuery(page, pageSize), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("sent/{id:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.NotificationsManage)]
    public async Task<IActionResult> GetSentById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetSentNotificationByIdQuery(id), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("sent/{id:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.NotificationsManage)]
    public async Task<IActionResult> DeleteSent(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new DeleteSentNotificationCommand(id), cancellationToken);
        return this.ToActionResult(result);
    }
}
