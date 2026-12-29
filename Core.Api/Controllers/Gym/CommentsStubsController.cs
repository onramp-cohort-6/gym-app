using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 comments: replies, delete, likes (contract "M7 Social feed"). Stubs.</summary>
[ApiController]
[Route("api/v1/comments")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class CommentsStubsController : ControllerBase
{
    /// <summary>Like a comment; idempotent. Any member.</summary>
    [HttpPut("{id:guid}/like")]
    [Stub]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<LikeStateDto>> Like(Guid id) => this.StubOk(new LikeStateDto(id, true, Find(id).LikeCount + 1));

    /// <summary>Remove my like from a comment; idempotent. Any member.</summary>
    [HttpDelete("{id:guid}/like")]
    [Stub]
    [ProducesResponseType<BaseResponse<LikeStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<LikeStateDto>> Unlike(Guid id) => this.StubOk(new LikeStateDto(id, false, Find(id).LikeCount));

    private static CommentDto Find(Guid id) =>
        SocialSamples.Comments.Concat(SocialSamples.Replies).FirstOrDefault(c => c.Id == id) ?? SocialSamples.Comments[0];
}
