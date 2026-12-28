using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Commands.DeleteComment;
using Core.Application.Features.Social.Commands.SetCommentLike;
using Core.Application.Features.Social.Contracts;
using Core.Application.Features.Social.Queries.GetCommentReplies;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 comments (feature <c>gym.social</c>): replies, delete and likes.</summary>
[ApiController]
[Route("api/v1/comments")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class CommentsController(IMediator mediator) : ControllerBase
{
    /// <summary>Replies to a comment, cursor page, newest first (one reply level only). Any member.</summary>
    [HttpGet("{id:guid}/replies")]
    [ProducesResponseType<BaseResponse<CursorPage<CommentDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReplies(
        Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetCommentRepliesQuery(id, cursor, take), cancellationToken));

    /// <summary>Soft delete. Author only.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new DeleteCommentCommand(id), cancellationToken));

    /// <summary>Like a comment or reply; idempotent. Any member.</summary>
    [HttpPut("{id:guid}/like")]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Like(Guid id, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new SetCommentLikeCommand(id, true), cancellationToken));

    /// <summary>Remove my like from a comment; idempotent. Any member.</summary>
    [HttpDelete("{id:guid}/like")]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unlike(Guid id, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new SetCommentLikeCommand(id, false), cancellationToken));
}
