using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M1 gym administration of the session gym (contract "M1 Gym administration"). Stubs.</summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymAdminStubsController : ControllerBase
{
    /// <summary>Gym settings: address, phone, description, location, check-in radius, the booking and partner windows and whether a join needs approval. Gym admin (checked by the handler).</summary>
    [HttpGet("settings")]
    [Stub]
    [ProducesResponseType<BaseResponse<GymSettingsDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<GymSettingsDto>> GetSettings() => this.StubOk(GymAdminSamples.Settings);

    /// <summary>Update the gym settings; radius 25 to 1000 m. Gym admin (checked by the handler).</summary>
    [HttpPut("settings")]
    [Stub]
    [StubErrors("GymSettings.RadiusOutOfRange")]
    [ProducesResponseType<BaseResponse<GymSettingsDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<GymSettingsDto>> UpdateSettings([FromBody] UpdateGymSettingsRequest request) =>
        this.StubOk(new GymSettingsDto(request.Address, request.Phone, request.Description, request.Latitude, request.Longitude,
            request.CheckInRadiusMeters, request.BookingCancelWindowHours, request.PartnerRequestExpiryDays, request.DeclineWaitDays,
            request.JoinRequiresApproval));

    /// <summary>Members of the gym, offset page; filter by search, status (Pending, Active, Rejected, Left) and role name.</summary>
    [HttpGet("members")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.UsersRead)]
    [ProducesResponseType<BaseResponse<PagedResponse<GymMemberRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<GymMemberRowDto>>> GetMembers(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? search = null,
        [FromQuery] GymMemberStatus? status = null, [FromQuery] string? role = null)
    {
        var rows = GymAdminSamples.MemberRows
            .Where(r => search is null || r.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Where(r => status is null or GymMemberStatus.Active)
            .Where(r => role is null || string.Equals(r.RoleName, role, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return this.StubOk(StubPaging.Offset(rows, page, pageSize));
    }

    /// <summary>Find a member by name or member number (search min 2 chars, max 20 results). Needs users.read, checkin.manage or payments.record (checked by the handler).</summary>
    [HttpGet("members/lookup")]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<MemberLookupDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<MemberLookupDto>>> Lookup([FromQuery] string search) =>
        this.StubOk(new ListResponse<MemberLookupDto>(GymAdminSamples.Lookup(search)));

    /// <summary>
    /// Join requests (ER v4.2 join approval), offset page; status Pending (default) or Rejected. Needs checkin.manage
    /// (Admin, Manager, Front desk), because Front desk has no users.read for the members list.
    /// </summary>
    [HttpGet("join-requests")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
    [ProducesResponseType<BaseResponse<PagedResponse<JoinRequestRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<JoinRequestRowDto>>> GetJoinRequests(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] GymMemberStatus? status = null)
    {
        var wanted = status ?? GymMemberStatus.Pending;
        return this.StubOk(StubPaging.Offset(GymAdminSamples.JoinRequests.Where(r => r.Status == wanted).ToList(), page, pageSize));
    }

    /// <summary>Approve a pending join: the membership becomes Active. Needs checkin.manage.</summary>
    [HttpPost("members/{userId:guid}/approve")]
    [Stub]
    [StubErrors("Member.NotFound", "Member.NotPending")]
    [Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
    [ProducesResponseType<BaseResponse<JoinDecisionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<JoinDecisionDto>> ApproveJoin(Guid userId) =>
        this.StubOk(new JoinDecisionDto(userId, GymMemberStatus.Active, GymSamples.Now));

    /// <summary>Reject a pending join, with an optional reason for the member's notification (not stored). Needs checkin.manage.</summary>
    [HttpPost("members/{userId:guid}/reject")]
    [Stub]
    [StubErrors("Member.NotFound", "Member.NotPending")]
    [Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
    [ProducesResponseType<BaseResponse<JoinDecisionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<JoinDecisionDto>> RejectJoin(Guid userId, [FromBody] RejectJoinRequest request) =>
        this.StubOk(new JoinDecisionDto(userId, GymMemberStatus.Rejected, GymSamples.Now));

    /// <summary>One member: profile, points, level, last visit, current subscription and open dues.</summary>
    [HttpGet("members/{userId:guid}")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.UsersRead)]
    [ProducesResponseType<BaseResponse<GymMemberDetailDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<GymMemberDetailDto>> GetMember(Guid userId) => this.StubOk(GymAdminSamples.Detail(userId));

    /// <summary>Dashboard tiles: members today, check-ins, bookings, overdue dues, open reports, comeback results.</summary>
    [HttpGet("dashboard")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.DashboardAccess)]
    [ProducesResponseType<BaseResponse<GymDashboardDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<GymDashboardDto>> GetDashboard() => this.StubOk(GymAdminSamples.Dashboard);
}
