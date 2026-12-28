using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>
/// M1 public gym directory (contract "M1 Gym discovery"). Every action here is anonymous: nothing in this controller may
/// read the caller or return anything that is not public. Stubs.
/// </summary>
[ApiController]
[Route("api/v1/directory")]
[AllowAnonymous]
[GymModule(GymModuleTag.M1)]
public sealed class DirectoryStubsController : ControllerBase
{
    /// <summary>The fixed city and amenity lists, in English and Arabic. No account needed.</summary>
    [HttpGet("options")]
    [Stub]
    [ProducesResponseType<BaseResponse<DirectoryOptionsDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<DirectoryOptionsDto>> GetOptions() => this.StubOk(DirectorySamples.Options);

    /// <summary>Listed gyms, offset page ordered by name; filter by search text, city code and area. No account needed.</summary>
    [HttpGet("gyms")]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<DirectoryGymRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<DirectoryGymRowDto>>> ListGyms(
        [FromQuery] string? search = null, [FromQuery] string? city = null, [FromQuery] string? area = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        this.StubOk(StubPaging.Offset(DirectorySamples.Rows(search, city, area), page, pageSize));

    /// <summary>The public profile of a listed gym. No account needed.</summary>
    [HttpGet("gyms/{gymId:guid}")]
    [Stub]
    [StubErrors("Directory.GymNotFound")]
    [ProducesResponseType<BaseResponse<DirectoryGymDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<DirectoryGymDto>> GetGym(Guid gymId) => this.StubOk(DirectorySamples.Gym(gymId));
}
