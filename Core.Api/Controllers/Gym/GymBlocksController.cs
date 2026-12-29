using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Commands.BlockPerson;
using Core.Application.Features.Gyms.Commands.UnblockPerson;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetBlockedPeople;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M1 people the session gym blocked from joining (contract "M1 Gym discovery"). Needs <c>checkin.manage</c>.</summary>
[ApiController]
[Route("api/v1/gyms/mine/blocks")]
[Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
[GymModule(GymModuleTag.M1)]
public sealed class GymBlocksController(IMediator mediator) : ControllerBase
{
    /// <summary>Blocked people, offset page, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<PagedResponse<BlockedPersonDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBlocked([FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetBlockedPeopleQuery(page, pageSize), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Block a person from joining this gym and reject their pending request. Repeating it changes nothing.</summary>
    [HttpPut("{userId:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Block(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new BlockPersonCommand(userId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Unblock. Repeating it, or unblocking someone who is not blocked, changes nothing.</summary>
    [HttpDelete("{userId:guid}")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Unblock(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UnblockPersonCommand(userId), cancellationToken);
        return this.ToActionResult(result);
    }
}
