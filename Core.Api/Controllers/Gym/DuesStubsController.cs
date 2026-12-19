using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Memberships.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M2 dues (contract "M2 Memberships and accounting"). Stubs.</summary>
[ApiController]
[Route("api/v1/dues")]
[Authorize(Policy = PermissionCatalog.Policies.MembershipsManage)]
[GymModule(GymModuleTag.M2)]
public sealed class DuesStubsController : ControllerBase
{
    /// <summary>Dues, offset page; filter by status (Open, Paid, Overdue, Waived) and userId.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<DueDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<DueDto>>> GetDues(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] DueStatus? status = null, [FromQuery] Guid? userId = null) =>
        this.StubOk(StubPaging.Offset(
            MembershipSamples.Dues.Where(d => (status is null || d.Status == status) && (userId is null || d.Member.UserId == userId)).ToList(),
            page, pageSize));

    /// <summary>Waive a due; the reason is required.</summary>
    [HttpPost("{id:guid}/waive")]
    [Stub]
    [ProducesResponseType<BaseResponse<DueDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<DueDto>> Waive(Guid id, [FromBody] WaiveDueRequest request) =>
        this.StubOk((MembershipSamples.Dues.FirstOrDefault(d => d.Id == id) ?? MembershipSamples.OmarDue with { Id = id })
            with { Status = DueStatus.Waived, WaivedReason = request.Reason });
}
