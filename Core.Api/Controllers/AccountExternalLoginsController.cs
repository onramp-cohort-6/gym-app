using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Application.Features.ExternalLogins.Commands.LinkGoogleAccount;
using Core.Application.Features.ExternalLogins.Commands.UnlinkExternalLogin;
using Core.Application.Features.ExternalLogins.Queries.GetMyExternalLogins;

namespace Core.Api.Controllers;

/// <summary>"Connected accounts" in account settings (Phase 9): list, link and unlink external sign-in providers.</summary>
[ApiController]
[Route("api/v1/account/external-logins")]
[Authorize]
public sealed class AccountExternalLoginsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMyExternalLoginsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Links a Google account, proven by a fresh Google ID token (403 <c>Feature.Disabled</c> while Google sign-in is off).</summary>
    [HttpPost("google")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> LinkGoogle(LinkGoogleAccountCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Unlinks a provider; 409 <c>ExternalLogin.LastSignInMethod</c> when it is the only way the user can sign in.</summary>
    [HttpDelete("{provider}")]
    public async Task<IActionResult> Unlink(string provider, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UnlinkExternalLoginCommand(provider), cancellationToken);
        return this.ToActionResult(result);
    }
}
