using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Gyms.Commands.ApproveJoin;
using Core.Application.Features.Gyms.Commands.RejectJoin;
using Core.Application.Features.Gyms.Commands.RemoveGymMember;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetJoinRequests;
using Core.Domain.Identity;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M1 join approval of the session gym (contract "M1 Gym administration"). Needs <c>checkin.manage</c> (Admin, Manager and
/// Front desk), because Front desk has no <c>users.read</c> for the members list.
/// </summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
[GymModule(GymModuleTag.M1)]
public sealed class GymJoinRequestsController(IMediator mediator) : ControllerBase
{
    /// <summary>Join requests, offset page; status Pending (default) or Rejected.</summary>
    [HttpGet("join-requests")]
    [ProducesResponseType<BaseResponse<Core.Application.Common.Paging.PagedResponse<JoinRequestRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetJoinRequests(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] GymMemberStatus? status = null, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetJoinRequestsQuery(page, pageSize, status), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Approve a pending join: the membership becomes Active.</summary>
    [HttpPost("members/{userId:guid}/approve")]
    [ProducesResponseType<BaseResponse<JoinDecisionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ApproveJoin(Guid userId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ApproveJoinCommand(userId), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Reject a pending join, with an optional reason (max 200) for the member's notification only; it is not stored.</summary>
    [HttpPost("members/{userId:guid}/reject")]
    [ProducesResponseType<BaseResponse<JoinDecisionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RejectJoin(Guid userId, [FromBody] RejectJoinRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RejectJoinCommand(userId, request.Reason), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Remove an Active member: the membership becomes Left and access ends on the next request. Future bookings are released.</summary>
    [HttpPost("members/{userId:guid}/remove")]
    [ProducesResponseType<BaseResponse<MemberRemovedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveMember(Guid userId, [FromBody] RemoveMemberRequest? request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RemoveGymMemberCommand(userId, request?.HideContent ?? false), cancellationToken);
        return this.ToActionResult(result);
    }
}
