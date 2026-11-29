using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Account.Commands.AddSocialLink;
using Core.Application.Features.Account.Commands.DeleteSocialLink;
using Core.Application.Features.Account.Commands.UpdateSocialLink;
using Core.Application.Features.Account.Queries.GetMySocialLinks;

namespace Core.Api.Controllers;

[ApiController]
[Route("api/v1/account")]
[Authorize]
public sealed class AccountSocialLinksController(IMediator mediator) : ControllerBase
{
    [HttpGet("social-links")]
    public async Task<IActionResult> GetSocialLinks(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetMySocialLinksQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("social-links")]
    public async Task<IActionResult> AddSocialLink(AddSocialLinkCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("social-links/{socialLinkId:guid}")]
    public async Task<IActionResult> UpdateSocialLink(Guid socialLinkId, UpdateSocialLinkCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command with { SocialLinkId = socialLinkId }, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("social-links/{socialLinkId:guid}")]
    public async Task<IActionResult> DeleteSocialLink(Guid socialLinkId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteSocialLinkCommand(socialLinkId), cancellationToken);
        return this.ToActionResult(result);
    }
}
