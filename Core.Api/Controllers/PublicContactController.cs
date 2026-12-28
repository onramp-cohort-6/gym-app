using MediatR;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Application.Features.Public.Queries.GetPublicContact;

namespace Core.Api.Controllers;

/// <summary>Public: the download page shows these to visitors who have no account.</summary>
[ApiController]
[Route("api/v1/public/contact")]
public sealed class PublicContactController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetPublicContactQuery(), cancellationToken);
        return this.ToActionResult(result);
    }
}
