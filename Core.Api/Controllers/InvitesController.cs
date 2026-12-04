using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Application.Features.Workspaces.Commands.AcceptWorkspaceInvite;
using Core.Application.Features.Workspaces.Queries.GetWorkspaceInvite;

namespace Core.Api.Controllers;

/// <summary>Public — accepting a workspace invite happens before the person has an account
/// (or a session), so neither endpoint here can require <c>[Authorize]</c>.</summary>
[ApiController]
[Route("api/v1/[controller]")]
[AllowAnonymous]
[EnableRateLimiting("auth")]
public sealed class InvitesController(IMediator mediator) : ControllerBase
{
    [HttpGet("{token}")]
    public async Task<IActionResult> Get(string token, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetWorkspaceInviteQuery(token), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("{token}/accept")]
    public async Task<IActionResult> Accept(string token, [FromBody] AcceptWorkspaceInviteBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new AcceptWorkspaceInviteCommand(token, body.FirstName, body.LastName, body.Password),
            cancellationToken);
        return this.ToActionResult(result);
    }
}

public sealed record AcceptWorkspaceInviteBody(string? FirstName, string? LastName, string? Password);
