using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 story views and viewers (contract "M7 Social feed"). Stubs; the list is in <see cref="StoriesController"/>.</summary>
[ApiController]
[Route("api/v1/stories")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class StoriesStubsController : ControllerBase
{
    /// <summary>Record that the caller viewed a story; idempotent, and the owner's own view is not counted. Any member.</summary>
    [HttpPost("{id:guid}/views")]
    [Stub]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> RecordView(Guid id) => this.StubOk();

    /// <summary>Who viewed a story, cursor page. Story author only (checked by the handler).</summary>
    [HttpGet("{id:guid}/viewers")]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<StoryViewerDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<StoryViewerDto>>> GetViewers(Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(SocialSamples.Viewers, cursor, take));
}
