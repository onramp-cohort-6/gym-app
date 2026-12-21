using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 reels (contract "M7 Social feed"). Stub.</summary>
[ApiController]
[Route("api/v1/reels")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class ReelsStubsController : ControllerBase
{
    /// <summary>Cursor page of Reels, newest first. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<PostDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<PostDto>>> GetReels([FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(SocialSamples.Posts.Where(p => p.Type == PostType.Reel).ToList(), cursor, take));
}
