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

/// <summary>M1 people the session gym blocked from joining (contract "M1 Gym discovery"). Needs <c>checkin.manage</c>. Stubs.</summary>
[ApiController]
[Route("api/v1/gyms/mine/blocks")]
[Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
[GymModule(GymModuleTag.M1)]
public sealed class GymBlocksStubsController : ControllerBase
{
    /// <summary>Blocked people, offset page, newest first.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<BlockedPersonDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<BlockedPersonDto>>> GetBlocked([FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        this.StubOk(StubPaging.Offset(DirectorySamples.Blocked, page, pageSize));

    /// <summary>Block a person from joining this gym and reject their pending request. Repeating it changes nothing.</summary>
    [HttpPut("{userId:guid}")]
    [Stub]
    [StubErrors("Member.NotFound", "Block.ActiveMember")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Block(Guid userId) => this.StubOk();

    /// <summary>Unblock. Repeating it, or unblocking someone who is not blocked, changes nothing.</summary>
    [HttpDelete("{userId:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Unblock(Guid userId) => this.StubOk();
}
