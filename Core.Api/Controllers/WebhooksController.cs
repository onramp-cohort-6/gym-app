using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Webhooks.Commands.CreateWebhook;
using Core.Application.Features.Webhooks.Commands.DeleteWebhook;
using Core.Application.Features.Webhooks.Commands.RotateWebhookSecret;
using Core.Application.Features.Webhooks.Commands.SendWebhookTestEvent;
using Core.Application.Features.Webhooks.Commands.UpdateWebhook;
using Core.Application.Features.Webhooks.Queries.GetWebhook;
using Core.Application.Features.Webhooks.Queries.GetWebhookDeliveries;
using Core.Application.Features.Webhooks.Queries.GetWebhookDelivery;
using Core.Application.Features.Webhooks.Queries.GetWebhookEventTypes;
using Core.Application.Features.Webhooks.Queries.GetWebhooks;
using Core.Domain.Webhooks;

namespace Core.Api.Controllers;

/// <summary>
/// Outbound webhooks of one workspace (Plan.md Phase 14). Every action is workspace-admin only (platform admin, or an
/// Admin-level member of that workspace), checked in the handlers; there is no PermissionCatalog entry and no feature key.
/// The signing secret is returned exactly once, by create and rotate.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/workspaces/{workspaceId:guid}/webhooks")]
public sealed class WebhooksController(IMediator mediator) : ControllerBase
{
    /// <summary>The documented event catalog an endpoint can subscribe to.</summary>
    [HttpGet("event-types")]
    public async Task<IActionResult> EventTypes(Guid workspaceId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetWebhookEventTypesQuery(workspaceId), cancellationToken));

    [HttpGet]
    public async Task<IActionResult> List(Guid workspaceId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetWebhooksQuery(workspaceId), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(Guid workspaceId, [FromBody] CreateWebhookBody body, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(
            new CreateWebhookCommand(workspaceId, body.Name, body.Url, body.EventTypes ?? []), cancellationToken));

    [HttpGet("{webhookId:guid}")]
    public async Task<IActionResult> Get(Guid workspaceId, Guid webhookId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetWebhookQuery(workspaceId, webhookId), cancellationToken));

    [HttpPut("{webhookId:guid}")]
    public async Task<IActionResult> Update(Guid workspaceId, Guid webhookId, [FromBody] UpdateWebhookBody body, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(
            new UpdateWebhookCommand(workspaceId, webhookId, body.Name, body.Url, body.EventTypes ?? [], body.IsEnabled), cancellationToken));

    [HttpDelete("{webhookId:guid}")]
    public async Task<IActionResult> Delete(Guid workspaceId, Guid webhookId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new DeleteWebhookCommand(workspaceId, webhookId), cancellationToken));

    /// <summary>Replaces the signing secret; the new plain secret is in the response and cannot be read again.</summary>
    [HttpPost("{webhookId:guid}/rotate-secret")]
    public async Task<IActionResult> RotateSecret(Guid workspaceId, Guid webhookId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new RotateWebhookSecretCommand(workspaceId, webhookId), cancellationToken));

    /// <summary>Sends one signed <c>webhook.test</c> event now and returns the delivery with its outcome.</summary>
    [HttpPost("{webhookId:guid}/test")]
    public async Task<IActionResult> Test(Guid workspaceId, Guid webhookId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new SendWebhookTestEventCommand(workspaceId, webhookId), cancellationToken));

    [HttpGet("{webhookId:guid}/deliveries")]
    public async Task<IActionResult> Deliveries(
        Guid workspaceId, Guid webhookId, [FromQuery] WebhookDeliveryStatus? status = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetWebhookDeliveriesQuery(workspaceId, webhookId, status, page, pageSize), cancellationToken));

    [HttpGet("{webhookId:guid}/deliveries/{deliveryId:guid}")]
    public async Task<IActionResult> Delivery(Guid workspaceId, Guid webhookId, Guid deliveryId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetWebhookDeliveryQuery(workspaceId, webhookId, deliveryId), cancellationToken));
}

public sealed record CreateWebhookBody(string Name, string Url, List<string>? EventTypes);
public sealed record UpdateWebhookBody(string Name, string Url, List<string>? EventTypes, bool IsEnabled);
