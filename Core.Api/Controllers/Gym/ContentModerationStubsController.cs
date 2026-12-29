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

/// <summary>M7 list of posts, reels, stories and comments (contract "M7 Social feed"). Stub; hide and restore are in <see cref="ContentModerationController"/>.</summary>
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
}
