using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Commands.SendPartnerRequest;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.SearchPartners;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M8 train together (contract "M8 Train together", feature key <c>gym.trainTogether</c>): partner search and sending a request, any active
/// member of the session gym. List, accept, decline and cancel are still in <c>PartnerRequestsStubsController</c> (#195).
/// </summary>
[ApiController]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class PartnersController(IMediator mediator) : ControllerBase
{
    /// <summary>Cursor page of members looking for a partner; filter by name, goal, level and a gym-local time (HH:mm).</summary>
    [HttpGet("api/v1/partners/search")]
    [ProducesResponseType<BaseResponse<CursorPage<PartnerSearchRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Search(
        [FromQuery] string? search = null, [FromQuery] string? goal = null, [FromQuery] ExperienceLevel? level = null,
        [FromQuery] TimeOnly? time = null, [FromQuery] string? cursor = null, [FromQuery] int? take = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new SearchPartnersQuery(search, goal, level, time, cursor, take), cancellationToken));

    /// <summary>Ask a member to train together, with a suggested time (empty means my own times) and a message.</summary>
    [HttpPost("api/v1/partner-requests")]
    [ProducesResponseType<BaseResponse<PartnerRequestCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreatePartnerRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SendPartnerRequestCommand(request), cancellationToken));
}
