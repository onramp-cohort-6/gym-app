using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetStories;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 stories (feature <c>gym.social</c>): active members of the session gym. Views and viewers are still stubs.</summary>
[ApiController]
[Route("api/v1/stories")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class StoriesController(IMediator mediator) : ControllerBase
{
    /// <summary>Active stories grouped by author, unseen first. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ListResponse<StoryGroupDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStories(CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetStoriesQuery(), cancellationToken));
}
