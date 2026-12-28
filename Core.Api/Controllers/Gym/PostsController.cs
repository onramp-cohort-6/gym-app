using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Social.Commands.CreatePost;
using Core.Application.Features.Social.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>M7 posts (feature <c>gym.social</c>): active members of the session gym. The other post routes are still stubs.</summary>
[ApiController]
[Route("api/v1/posts")]
[Authorize]
[GymModule(GymModuleTag.M7)]
public sealed class PostsController(IMediator mediator) : ControllerBase
{
    /// <summary>Create a Post with a caption and one image mediaAssetId; Pending until the media is Ready. Any member.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<PostDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreatePostRequest request, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new CreatePostCommand(request), cancellationToken));
}
