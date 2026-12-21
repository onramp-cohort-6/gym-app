using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Memberships.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M2 membership plans (contract "M2 Memberships and accounting"). Stubs.</summary>
[ApiController]
[Route("api/v1/membership-plans")]
[Authorize]
[GymModule(GymModuleTag.M2)]
public sealed class MembershipPlansStubsController : ControllerBase
{
    /// <summary>Active plans for any member; memberships.manage also sees archived ones (checked by the handler).</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<MembershipPlanDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<MembershipPlanDto>>> GetPlans() => this.StubOk(new ListResponse<MembershipPlanDto>(MembershipSamples.Plans));

    /// <summary>Create a plan: name, description, duration days, price, sort order.</summary>
    [HttpPost]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.MembershipsManage)]
    [ProducesResponseType<BaseResponse<MembershipPlanDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MembershipPlanDto>> Create([FromBody] CreateMembershipPlanRequest request) =>
        this.StubOk(new MembershipPlanDto(Guid.Parse("6a1d0002-0001-4000-8000-0000000000ff"), request.Name, request.Description, request.DurationDays, request.Price, true, request.SortOrder));

    /// <summary>Update a plan. A price change never touches sold subscriptions.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.MembershipsManage)]
    [ProducesResponseType<BaseResponse<MembershipPlanDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MembershipPlanDto>> Update(Guid id, [FromBody] UpdateMembershipPlanRequest request) =>
        this.StubOk(new MembershipPlanDto(id, request.Name, request.Description, request.DurationDays, request.Price, true, request.SortOrder));

    /// <summary>Archive a plan (IsActive false); plans are never deleted.</summary>
    [HttpPost("{id:guid}/archive")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.MembershipsManage)]
    [ProducesResponseType<BaseResponse<MembershipPlanDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<MembershipPlanDto>> Archive(Guid id) =>
        this.StubOk((MembershipSamples.Plans.FirstOrDefault(p => p.Id == id) ?? MembershipSamples.Monthly) with { Id = id, IsActive = false });
}
