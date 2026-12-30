using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Commands.AddComment;
using Core.Application.Features.Social.Commands.CreatePost;
using Core.Application.Features.Social.Commands.SetPostLike;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetPostComments;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 posts (feature <c>gym.social</c>): active members of the session gym. The other post routes are still stubs.</summary>
[ApiController]
[Route("api/v1/posts")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class PostsController(IMediator mediator) : ControllerBase
{
    /// <summary>Create a Post (caption, one image up to 1080x1440) or a 24 h Story (image up to 1080x1920 or Ready video); Pending until the media is Ready. Any member.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<PostDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreatePostRequest request, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new CreatePostCommand(request), cancellationToken));

    /// <summary>Top-level comments of a post, cursor page, newest first. Any member.</summary>
    [HttpGet("{id:guid}/comments")]
    [ProducesResponseType<BaseResponse<CursorPage<CommentDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetComments(
        Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetPostCommentsQuery(id, cursor, take), cancellationToken));

    /// <summary>Comment with a body and an optional parentCommentId; a reply to a reply is refused. Any member.</summary>
    [HttpPost("{id:guid}/comments")]
    [ProducesResponseType<BaseResponse<CommentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] CreateCommentRequest request, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new AddCommentCommand(id, request), cancellationToken));

    /// <summary>Like a post; idempotent. Stories cannot be liked (409 Post.StoryNotLikeable). Any member.</summary>
    [HttpPut("{id:guid}/like")]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Like(Guid id, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new SetPostLikeCommand(id, true), cancellationToken));

    /// <summary>Remove my like; idempotent. Stories cannot be liked (409 Post.StoryNotLikeable). Any member.</summary>
    [HttpDelete("{id:guid}/like")]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unlike(Guid id, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new SetPostLikeCommand(id, false), cancellationToken));
}
