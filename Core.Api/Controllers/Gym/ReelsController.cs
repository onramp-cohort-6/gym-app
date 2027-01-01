using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetFeed;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 reels (feature <c>gym.social</c>): active members of the session gym.</summary>
[ApiController]
[Route("api/v1/reels")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class ReelsController(IMediator mediator) : ControllerBase
{
    /// <summary>Cursor page of Reels, newest first; only Published with Ready media. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<CursorPage<PostDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReels(
        [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetFeedQuery(cursor, take, ReelsOnly: true), cancellationToken));
}
