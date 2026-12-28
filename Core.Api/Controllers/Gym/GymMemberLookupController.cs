using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.LookupGymMembers;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M1 member picker for staff screens. Any signed-in user reaches the action; the handler needs one of <c>users.read</c>,
/// <c>checkin.manage</c> or <c>payments.record</c> (three alternatives cannot be one authorize policy).
/// </summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymMemberLookupController(IMediator mediator) : ControllerBase
{
    /// <summary>Find an Active member by name, username or member number (search min 2 chars, max 20 results); only id, name, photo and member number.</summary>
    [HttpGet("members/lookup")]
    [ProducesResponseType<BaseResponse<ListResponse<MemberLookupDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Lookup([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new LookupGymMembersQuery(search), cancellationToken);
        return this.ToActionResult(result);
    }
}
