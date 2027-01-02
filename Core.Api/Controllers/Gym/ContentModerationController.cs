using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Social.Commands.HideContent;
using Core.Application.Features.Social.Commands.RestoreContent;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetModeratedContent;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M7 staff list, hide and restore of posts, reels, stories and comments (feature <c>gym.social</c>, permission <c>moderation.manage</c>).</summary>
[ApiController]
[Route("api/v1/moderation")]
[Authorize(Policy = PermissionCatalog.Policies.ModerationManage)]
[GymModule(GymModuleTag.M7)]
public sealed class ContentModerationController(IMediator mediator) : ControllerBase
{
    /// <summary>Content for moderation, offset page; filter by type (Post, Reel, Story, Comment) and status.</summary>
    [HttpGet("content")]
    [ProducesResponseType<BaseResponse<PagedResponse<ModeratedContentDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContent(
        CancellationToken cancellationToken,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        [FromQuery] ModerationContentType? type = null, [FromQuery] ModerationContentStatus? status = null) =>
        this.ToActionResult(await mediator.Send(new GetModeratedContentQuery(page, pageSize, type, status), cancellationToken));

    /// <summary>Hide a post, reel or story with a reason; it leaves the app at once.</summary>
    [HttpPost("posts/{id:guid}/hide")]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> HidePost(Guid id, [FromBody] HideContentRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new HideContentCommand(ModeratedKind.Post, id, request.Reason), cancellationToken));

    /// <summary>Restore a post, reel or story that staff hid.</summary>
    [HttpPost("posts/{id:guid}/restore")]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RestorePost(Guid id, [FromBody] RestoreContentRequest? request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new RestoreContentCommand(ModeratedKind.Post, id, request?.Reason), cancellationToken));

    /// <summary>Hide a comment with a reason; it leaves the app at once.</summary>
    [HttpPost("comments/{id:guid}/hide")]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> HideComment(Guid id, [FromBody] HideContentRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new HideContentCommand(ModeratedKind.Comment, id, request.Reason), cancellationToken));

    /// <summary>Restore a comment that staff hid.</summary>
    [HttpPost("comments/{id:guid}/restore")]
    [ProducesResponseType<BaseResponse<ModerationResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RestoreComment(Guid id, [FromBody] RestoreContentRequest? request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new RestoreContentCommand(ModeratedKind.Comment, id, request?.Reason), cancellationToken));
}
