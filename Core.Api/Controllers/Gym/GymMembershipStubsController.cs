using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M1 hiding a former member's content (contract "M1 Sign in, gyms and profile"). Stub; leaving is <c>GymMembershipController</c>.</summary>
[ApiController]
[Route("api/v1/gyms/mine")]
[Authorize]
[GymModule(GymModuleTag.M1)]
public sealed class GymMembershipStubsController : ControllerBase
{
    /// <summary>Hide or show a former member's content: the gym's side of the leave choice.</summary>
    [HttpPut("members/{userId:guid}/content-hidden")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.UsersManage)]
    [StubErrors("Member.NotFound", "Member.NotLeft")]
    [ProducesResponseType<BaseResponse<ContentHiddenDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ContentHiddenDto>> SetContentHidden(Guid userId, [FromBody] SetContentHiddenRequest request) =>
        this.StubOk(new ContentHiddenDto(userId, request.Hide));
}
