using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.ChangeInitialCredentials;
using Core.Application.Features.Account.Commands.UpdateMySecurity;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountSecurityController(IMediator mediator) : ControllerBase
{
    [HttpPut("security")]
    public async Task<IActionResult> UpdateSecurity(UpdateMySecurityCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>The one-call credential rotation for accounts flagged
    /// <c>MustChangeCredentials</c> (the seeded admin). While the flag is set every other
    /// endpoint is blocked, so this is the only way out — it changes the email (the
    /// username) and the password together and clears the flag in a single save.</summary>
    [HttpPost("credentials/initial")]
    public async Task<IActionResult> ChangeInitialCredentials(ChangeInitialCredentialsCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }
}
