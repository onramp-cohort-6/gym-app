using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Settings.Commands.UpdateAppSettings;
using Core.Application.Features.Settings.Queries.GetAppSettings;

namespace Core.Api.Controllers;

/// <summary>
/// App-wide, SuperAdmin-editable behavior toggles (see Plan.md, Resolved Decisions Log, item 18). GET is public — a
/// frontend needs to know whether verification/MFA are required before a user is even logged
/// in, to decide what the login/register UI should show.
/// </summary>
[ApiController]
[Route("api/v1/settings")]
public sealed class SettingsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAppSettingsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut]
    [Authorize]
    public async Task<IActionResult> Update(UpdateAppSettingsCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }
}
