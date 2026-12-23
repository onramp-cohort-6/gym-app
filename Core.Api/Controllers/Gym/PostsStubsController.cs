using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 posts, their likes and comments (contract "M7 Social feed"). Stubs.</summary>
[ApiController]
[Route("api/v1/posts")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class PostsStubsController : ControllerBase
{
    /// <summary>Create a Post, Reel or Story with caption and mediaAssetId; Pending until the media is Ready. Any member.</summary>
    [HttpPost]
    [Stub]
    [ProducesResponseType<BaseResponse<PostDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PostDto>> Create([FromBody] CreatePostRequest request) =>
        this.StubOk(new PostDto(Guid.Parse("6a1d0007-0001-4000-8000-0000000000ff"), request.Type, GymSamples.Layla.Ref, request.Caption, request.MediaAssetId,
            null, null, null, null, PostStatus.Pending, GymSamples.Now, request.Type == PostType.Story ? GymSamples.Now.AddHours(24) : null, 0, 0, 0, false));

    /// <summary>One post with my like flag. Any member.</summary>
    [HttpGet("{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse<PostDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PostDto>> GetPost(Guid id) => this.StubOk(Find(id));

    /// <summary>Soft delete. Author only (checked by the handler).</summary>
    [HttpDelete("{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Delete(Guid id) => this.StubOk();

    /// <summary>Like a post; idempotent. Stories cannot be liked. Any member.</summary>
    [HttpPut("{id:guid}/like")]
    [Stub]
    [StubErrors("Post.StoryNotLikeable")]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<LikeStateDto>> Like(Guid id)
    {
        var post = Find(id);
        return this.StubOk(new LikeStateDto(id, true, post.LikedByMe ? post.LikeCount : post.LikeCount + 1));
    }

    /// <summary>Remove my like; idempotent. Stories cannot be liked. Any member.</summary>
    [HttpDelete("{id:guid}/like")]
    [Stub]
    [StubErrors("Post.StoryNotLikeable")]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<LikeStateDto>> Unlike(Guid id)
    {
        var post = Find(id);
        return this.StubOk(new LikeStateDto(id, false, post.LikedByMe ? post.LikeCount - 1 : post.LikeCount));
    }

    /// <summary>Top-level comments of a post, cursor page. Any member.</summary>
    [HttpGet("{id:guid}/comments")]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<CommentDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<CommentDto>>> GetComments(Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(SocialSamples.Comments.Select(c => c with { PostId = id }).ToList(), cursor, take));

    /// <summary>Comment with a body and an optional parentCommentId; a reply to a reply is refused. Any member.</summary>
    [HttpPost("{id:guid}/comments")]
    [Stub]
    [StubErrors("Comment.ReplyTooDeep")]
    [ProducesResponseType<BaseResponse<CommentDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CommentDto>> AddComment(Guid id, [FromBody] CreateCommentRequest request) =>
        this.StubOk(new CommentDto(Guid.Parse("6a1d0007-0002-4000-8000-0000000000ff"), id, request.ParentCommentId, GymSamples.Layla.Ref, request.Body,
            CommentStatus.Published, GymSamples.Now, 0, 0, false));

    private static PostDto Find(Guid id) => SocialSamples.All.FirstOrDefault(p => p.Id == id) ?? SocialSamples.Posts[0] with { Id = id };
}
