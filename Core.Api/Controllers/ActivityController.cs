using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Authentication;
using Core.Api.Common.Mapping;
using Core.Application.Features.ActivityLog.Queries.GetActivityLog;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public sealed class ActivityController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AcceptsApiKey, EnableRateLimiting(ApiKeyDefaults.RateLimitPolicy)]
    [Authorize(Policy = PermissionCatalog.Policies.ActivityRead)]
    public async Task<IActionResult> Get(
        [FromQuery] Guid? userId,
        [FromQuery] Guid? workspaceId,
        [FromQuery] string? entityType,
        [FromQuery] Guid? entityId,
        [FromQuery] string? action,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetActivityLogQuery(
            userId,
            workspaceId,
            entityType,
            entityId,
            action,
            from,
            to,
            page,
            pageSize), cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpGet("users/{userId:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ActivityRead)]
    public async Task<IActionResult> GetUserTimeline(
        Guid userId,
        [FromQuery] Guid? workspaceId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetActivityLogQuery(
            UserId: userId,
            WorkspaceId: workspaceId,
            EntityType: null,
            EntityId: null,
            Action: null,
            From: from,
            To: to,
            Page: page,
            PageSize: pageSize), cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpGet("entities/{type}/{id:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ActivityRead)]
    public async Task<IActionResult> GetEntityHistory(
        string type,
        Guid id,
        [FromQuery] Guid? workspaceId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetActivityLogQuery(
            UserId: null,
            WorkspaceId: workspaceId,
            EntityType: type,
            EntityId: id,
            Action: null,
            From: from,
            To: to,
            Page: page,
            PageSize: pageSize), cancellationToken);

        return this.ToActionResult(result);
    }
}
