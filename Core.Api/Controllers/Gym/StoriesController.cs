using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Commands.RecordStoryView;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetStories;
using Core.Application.Features.Social.Queries.GetStoryViewers;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 stories (feature <c>gym.social</c>): active members of the session gym.</summary>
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

    /// <summary>Record that the caller viewed a story; idempotent, and the owner's own view is not counted. Any member.</summary>
    [HttpPost("{id:guid}/views")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RecordView(Guid id, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new RecordStoryViewCommand(id), cancellationToken));

    /// <summary>Who viewed a story, cursor page. Story author only (403 Post.NotAuthor).</summary>
    [HttpGet("{id:guid}/viewers")]
    [ProducesResponseType<BaseResponse<CursorPage<StoryViewerDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetViewers(
        Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetStoryViewersQuery(id, cursor, take), cancellationToken));
}
