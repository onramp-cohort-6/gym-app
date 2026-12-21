using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M11 buddy suggestions (contract "M11 Buddy suggestions", feature key <c>gym.ai.buddyMatching</c>). Stubs.
/// "Send request" on a suggestion uses <c>POST /partner-requests</c>.
/// </summary>
[ApiController]
[Route("api/v1/buddy-suggestions")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class BuddySuggestionsStubsController : ControllerBase
{
    /// <summary>My current suggestions with the AI explanation and shared factors. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<BuddySuggestionDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<BuddySuggestionDto>>> Get() =>
        this.StubOk(new ListResponse<BuddySuggestionDto>(TrainTogetherSamples.Suggestions));

    /// <summary>Hide a suggestion. Own suggestions only.</summary>
    [HttpPost("{id:guid}/dismiss")]
    [Stub]
    [StubErrors("Buddy.NotFound")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Dismiss(Guid id) => this.StubOk();
}
