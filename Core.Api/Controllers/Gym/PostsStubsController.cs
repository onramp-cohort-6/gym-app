using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Social.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 posts (contract "M7 Social feed"). Stubs.</summary>
[ApiController]
[Route("api/v1/posts")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class PostsStubsController : ControllerBase
{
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

    private static PostDto Find(Guid id) => SocialSamples.All.FirstOrDefault(p => p.Id == id) ?? SocialSamples.Posts[0] with { Id = id };
}
