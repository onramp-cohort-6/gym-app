using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Commands.AcceptPartnerRequest;
using Core.Application.Features.Chat.Commands.CancelPartnerRequest;
using Core.Application.Features.Chat.Commands.DeclinePartnerRequest;
using Core.Application.Features.Chat.Commands.SendPartnerRequest;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.ListPartnerRequests;
using Core.Application.Features.Chat.Queries.SearchPartners;
using Core.Application.Features.Gyms.Contracts;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M8 train together (contract "M8 Train together", feature key <c>gym.trainTogether</c>): partner search and sending a request, any active
/// member of the session gym. Accept, decline and cancel answer a request (#195).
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

    /// <summary>Cursor page of my incoming or outgoing requests. Any member.</summary>
    [HttpGet("api/v1/partner-requests")]
    [EndpointName("PartnerRequests_Get")] // the name the stub published; generated clients use it
    [ProducesResponseType<BaseResponse<CursorPage<PartnerRequestDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] PartnerRequestDirection direction = PartnerRequestDirection.Incoming, [FromQuery] string? cursor = null,
        [FromQuery] int? take = null, CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new ListPartnerRequestsQuery(direction, cursor, take), cancellationToken));

    /// <summary>Ask a member to train together, with a suggested time (empty means my own times) and a message.</summary>
    [HttpPost("api/v1/partner-requests")]
    [ProducesResponseType<BaseResponse<PartnerRequestCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreatePartnerRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SendPartnerRequestCommand(request), cancellationToken));

    /// <summary>Accept a request: creates the partnership and its chat. Receiver only (another member's request is 404).</summary>
    [HttpPost("api/v1/partner-requests/{id:guid}/accept")]
    [ProducesResponseType<BaseResponse<PartnerRequestAcceptedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Accept(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new AcceptPartnerRequestCommand(id), cancellationToken));

    /// <summary>Decline a request; the sender waits the gym's decline wait before asking again. Receiver only.</summary>
    [HttpPost("api/v1/partner-requests/{id:guid}/decline")]
    [ProducesResponseType<BaseResponse<PartnerRequestStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Decline(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new DeclinePartnerRequestCommand(id), cancellationToken));

    /// <summary>Withdraw my own request. Sender only.</summary>
    [HttpPost("api/v1/partner-requests/{id:guid}/cancel")]
    [ProducesResponseType<BaseResponse<PartnerRequestStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CancelPartnerRequestCommand(id), cancellationToken));
}
