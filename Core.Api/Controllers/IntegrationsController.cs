using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Integrations.Commands.DeleteAppIntegrationIcon;
using Core.Application.Features.Integrations.Commands.SendTestEmail;
using Core.Application.Features.Integrations.Commands.UpdateAppIntegration;
using Core.Application.Features.Integrations.Commands.UploadAppIntegrationIcon;
using Core.Application.Features.Integrations.Queries.GetAppIntegrations;
using Core.Application.Features.Integrations.Queries.ListResendTemplates;

namespace Core.Api.Controllers;

/// <summary>
/// App-wide, SuperAdmin-only third-party provider registry (see
/// docs/superpowers/specs/2026-08-12-app-integrations-design.md). Every action here is gated
/// in its handler by <c>caller.IsPlatformAdmin</c> — not a <c>PermissionCatalog</c> policy —
/// because these rows carry live credentials for the whole app.
/// </summary>
[ApiController]
[Route("api/v1/integrations")]
[Authorize]
public sealed class IntegrationsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAppIntegrationsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateAppIntegrationCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { Id = id }, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{id:guid}/icon")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadIcon(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var result = await mediator.Send(new UploadAppIntegrationIconCommand(id, stream, file.ContentType, file.Length), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id:guid}/icon")]
    public async Task<IActionResult> DeleteIcon(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteAppIntegrationIconCommand(id), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>The templates published in the Resend account (picker for the test panel). A bad or sending-only key returns an error text, not a failure.</summary>
    [HttpGet("{id:guid}/resend-templates")]
    public async Task<IActionResult> ListResendTemplates(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new ListResendTemplatesQuery(id), cancellationToken));

    [HttpPost("{id:guid}/send-test-email")]
    public async Task<IActionResult> SendTestEmail(Guid id, SendTestEmailCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { IntegrationId = id }, cancellationToken);
        return this.ToActionResult(result);
    }
}
