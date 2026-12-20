using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Application.Features.Notifications.Commands.ArchiveNotification;
using Core.Application.Features.Notifications.Commands.DeleteUserNotification;
using Core.Application.Features.Notifications.Commands.MarkAllNotificationsRead;
using Core.Application.Features.Notifications.Commands.MarkNotificationRead;
using Core.Application.Features.Notifications.Queries.GetNotifications;
using Core.Application.Features.Notifications.Queries.GetUnreadCount;
using Core.Domain.Notifications;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class NotificationsController(IMediator mediator) : ControllerBase
{
    // ── User inbox ────────────────────────────────────────────────────────────

    [HttpGet]
    [ProducesResponseType<BaseResponse<NotificationPageResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetInbox(
        [FromQuery] string? filter,
        [FromQuery] NotificationType? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetNotificationsQuery(filter, type, page, pageSize), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("unread-count")]
    [ProducesResponseType<BaseResponse<int>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetUnreadCountQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("{id:guid}/read")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new MarkNotificationReadCommand(id), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("read-all")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new MarkAllNotificationsReadCommand(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("{id:guid}/archive")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new ArchiveNotificationCommand(id), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> DeleteOwn(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new DeleteUserNotificationCommand(id), cancellationToken);
        return this.ToActionResult(result);
    }
}
