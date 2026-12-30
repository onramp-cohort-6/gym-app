using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Commands.EndPartnership;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Chat.Queries.GetMyPartnerships;

namespace Core.Api.Controllers.Gym;

/// <summary>M8 partnerships (contract "M8 Train together", feature key <c>gym.trainTogether</c>), any active member of the session gym.</summary>
[ApiController]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class PartnershipsController(IMediator mediator) : ControllerBase
{
    /// <summary>End a partnership; the chat becomes read-only and keeps its history. Either partner, alone.</summary>
    [HttpPost("api/v1/partnerships/{id:guid}/end")]
    [ProducesResponseType<BaseResponse<PartnershipEndedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> End(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new EndPartnershipCommand(id), cancellationToken));
}

/// <summary>M8 the caller's partnerships.</summary>
[ApiController]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class MyPartnershipsController(IMediator mediator) : ControllerBase
{
    /// <summary>My partnerships, active and ended, each with its chat; a member can have several active ones.</summary>
    [HttpGet("api/v1/me/partnerships")]
    [ProducesResponseType<BaseResponse<ListResponse<PartnershipDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetMyPartnershipsQuery(), cancellationToken));
}
