using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 the caller's own join requests (contract "M1 Gym discovery"). Any signed-in person. Stubs.</summary>
[ApiController]
[Route("api/v1/me/join-requests")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class MyJoinRequestsStubsController : ControllerBase
{
    /// <summary>Ask a listed gym to let you join. Needs a verified email. Repeating it returns the waiting request.</summary>
    [HttpPost]
    [Stub]
    [StubErrors("Directory.GymNotFound", "Gym.AlreadyMember", "Gym.JoinNotAllowed", "JoinRequest.EmailNotVerified",
        "JoinRequest.Unavailable", "JoinRequest.TooSoon", "JoinRequest.TooManyOpen", "JoinRequest.RateLimited")]
    [ProducesResponseType<BaseResponse<MyJoinRequestDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MyJoinRequestDto>> Send([FromBody] SendJoinRequestRequest request) =>
        this.StubOk(DirectorySamples.Sent(request.GymId));

    /// <summary>Your pending requests, from the directory and from a code, newest first.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<MyJoinRequestDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<MyJoinRequestDto>>> GetMine() =>
        this.StubOk(new ListResponse<MyJoinRequestDto>(DirectorySamples.MyRequests));

    /// <summary>Cancel one of your pending requests.</summary>
    [HttpDelete("{id:guid}")]
    [Stub]
    [StubErrors("JoinRequest.NotFound", "JoinRequest.NotPending")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Cancel(Guid id) => this.StubOk();
}
