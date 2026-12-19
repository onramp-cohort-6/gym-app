using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Social.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M7 moderation of posts, reels, stories and comments (contract "M7 Social feed"). Stubs.</summary>
[ApiController]
[Route("api/v1/moderation")]
[Authorize(Policy = PermissionCatalog.Policies.ModerationManage)]
[GymModule(GymModuleTag.M7)]
public sealed class ContentModerationStubsController : ControllerBase
{
    /// <summary>Content for moderation, offset page; filter by type (Post, Reel, Story, Comment) and status.</summary>
    [HttpGet("content")]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<ModeratedContentDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<ModeratedContentDto>>> GetContent(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] ModerationContentType? type = null, [FromQuery] ModerationContentStatus? status = null) =>
        this.StubOk(StubPaging.Offset(
            SocialSamples.Moderation.Where(c => (type is null || c.Type == type) && (status is null || c.Status == status)).ToList(), page, pageSize));

    /// <summary>Hide a post, reel or story with a reason; it leaves the app at once.</summary>
    [HttpPost("posts/{id:guid}/hide")]
    [Stub]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ModerationResultDto>> HidePost(Guid id, [FromBody] HideContentRequest request) =>
        this.StubOk(new ModerationResultDto(id, ModerationContentStatus.Hidden));

    /// <summary>Restore a hidden post, reel or story.</summary>
    [HttpPost("posts/{id:guid}/restore")]
    [Stub]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ModerationResultDto>> RestorePost(Guid id, [FromBody] RestoreContentRequest request) =>
        this.StubOk(new ModerationResultDto(id, ModerationContentStatus.Published));

    /// <summary>Hide a comment with a reason; it leaves the app at once.</summary>
    [HttpPost("comments/{id:guid}/hide")]
    [Stub]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ModerationResultDto>> HideComment(Guid id, [FromBody] HideContentRequest request) =>
        this.StubOk(new ModerationResultDto(id, ModerationContentStatus.Hidden));

    /// <summary>Restore a hidden comment.</summary>
    [HttpPost("comments/{id:guid}/restore")]
    [Stub]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ModerationResultDto>> RestoreComment(Guid id, [FromBody] RestoreContentRequest request) =>
        this.StubOk(new ModerationResultDto(id, ModerationContentStatus.Published));
}
