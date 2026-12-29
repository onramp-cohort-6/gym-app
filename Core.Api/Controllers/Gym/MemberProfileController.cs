using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetMemberProfile;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 another member's profile (contract "M1 Staff shortcuts and member profile"): public fields, level and badges only.</summary>
[ApiController]
[Route("api/v1/gyms/mine/members/{userId:guid}/profile")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class MemberProfileController(IMediator mediator) : ControllerBase
{
    /// <summary>A member's profile with level and badges; partners also get the conversation id (not yet). Any active member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<MemberProfileDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(Guid userId, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetMemberProfileQuery(userId), cancellationToken));
}
