using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Ai.Buddy.Commands.DismissBuddySuggestion;
using Core.Application.Features.Ai.Buddy.Queries.GetBuddySuggestions;
using Core.Application.Features.Ai.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M11 buddy suggestions (contract "M11 Buddy suggestions", feature key <c>gym.ai.buddyMatching</c>), any active member of the
/// session gym. "Send request" on a suggestion uses <c>POST /partner-requests</c>.
/// </summary>
[ApiController]
[Route("api/v1/buddy-suggestions")]
[Authorize]
[GymModule(GymModuleTag.M11)]
public sealed class BuddySuggestionsController(IMediator mediator) : ControllerBase
{
    /// <summary>My current suggestions with the AI explanation and shared factors; made on the first read.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ListResponse<BuddySuggestionDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetBuddySuggestionsQuery(), cancellationToken));

    /// <summary>Hide a suggestion for good. Own suggestions only.</summary>
    [HttpPost("{id:guid}/dismiss")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Dismiss(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new DismissBuddySuggestionCommand(id), cancellationToken));
}
