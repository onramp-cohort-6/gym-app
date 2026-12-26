using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetGymMember;
using Core.Application.Features.Gyms.Queries.GetGymMembers;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M1 members of the session gym for staff (contract "M1 Gym administration"). Needs <c>users.read</c>.</summary>
[ApiController]
[Route("api/v1/gyms/mine/members")]
[Authorize(Policy = PermissionCatalog.Policies.UsersRead)]
[GymModule(GymModuleTag.M1)]
public sealed class GymMembersController(IMediator mediator) : ControllerBase
{
    /// <summary>Members of the gym, offset page; filter by search (name, username, member number), status (Pending, Active, Rejected, Left; default Active) and role name.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<PagedResponse<GymMemberRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMembers(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null,
        [FromQuery] GymMemberStatus? status = null, [FromQuery] string? role = null, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetGymMembersQuery(page, pageSize, search, status, role), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>One member: profile, points, level, last visit, current subscription and open dues (the last two stay empty until the membership tables exist).</summary>
    [HttpGet("{userId:guid}")]
    [ProducesResponseType<BaseResponse<GymMemberDetailDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMember(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetGymMemberQuery(userId), cancellationToken);
        return this.ToActionResult(result);
    }
}
