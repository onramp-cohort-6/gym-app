using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Authentication;
using Core.Api.Common.Mapping;
using Core.Application.Features.ApiKeys.Commands.CreateApiKey;
using Core.Application.Features.ApiKeys.Commands.RevokeApiKey;
using Core.Application.Features.ApiKeys.Queries.GetApiKeys;
using Core.Application.Features.ApiKeys.Queries.GetApiKeyScopes;
using Core.Application.Features.ApiKeys.Queries.GetCurrentApiKey;

namespace Core.Api.Controllers;

/// <summary>
/// Per-workspace API keys (Phase 13). The management endpoints (<c>/workspaces/mine/api-keys</c>) act on the
/// caller's session workspace ("mine") and are user-session only: they never accept an API key, and the handlers
/// additionally require a workspace admin. <c>GET /api-key/me</c> is the one endpoint here an API key can call.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class ApiKeysController(IMediator mediator) : ControllerBase
{
    /// <summary>One page of the session workspace's keys (active, expired, revoked), newest first. No key material is ever returned.</summary>
    [HttpGet("workspaces/mine/api-keys")]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetApiKeysQuery(page, pageSize), cancellationToken));

    /// <summary>The scopes a key may have, and which of them the caller can grant.</summary>
    [HttpGet("workspaces/mine/api-keys/scopes")]
    public async Task<IActionResult> Scopes(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetApiKeyScopesQuery(), cancellationToken));

    /// <summary>Mints a key. The plaintext <c>key</c> in the response is shown this once and cannot be retrieved again.</summary>
    [HttpPost("workspaces/mine/api-keys")]
    public async Task<IActionResult> Create(CreateApiKeyCommand command, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(command, cancellationToken));

    /// <summary>Revokes a key; it is refused from the next request on.</summary>
    [HttpDelete("workspaces/mine/api-keys/{apiKeyId:guid}")]
    public async Task<IActionResult> Revoke(Guid apiKeyId, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new RevokeApiKeyCommand(apiKeyId), cancellationToken));

    /// <summary>For an integration: which workspace and permissions the presented <c>X-Api-Key</c> has. A user token gets 403.</summary>
    [HttpGet("api-key/me")]
    [AcceptsApiKey, EnableRateLimiting(ApiKeyDefaults.RateLimitPolicy)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetCurrentApiKeyQuery(), cancellationToken));
}
