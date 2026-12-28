using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.RateLimiting;
using Core.Application.Features.Gyms.Contracts;
using Core.Application.Features.Gyms.Queries.GetDirectoryGym;
using Core.Application.Features.Gyms.Queries.GetDirectoryOptions;
using Core.Application.Features.Gyms.Queries.ListDirectoryGyms;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M1 public gym directory (contract "M1 Gym discovery"). Every action here is anonymous: nothing in this controller may
/// read the caller or return anything that is not public.
/// </summary>
[ApiController]
[Route("api/v1/directory")]
[AllowAnonymous]
[EnableRateLimiting(DirectoryRateLimits.Policy)]
[GymModule(GymModuleTag.M1)]
public sealed class DirectoryController(IMediator mediator) : ControllerBase
{
    /// <summary>The fixed city and amenity lists, in English and Arabic. No account needed.</summary>
    [HttpGet("options")]
    [ProducesResponseType<BaseResponse<DirectoryOptionsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOptions(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetDirectoryOptionsQuery(), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>Listed gyms, offset page ordered by name; filter by search text, city code and area. No account needed.</summary>
    [HttpGet("gyms")]
    [ProducesResponseType<BaseResponse<Core.Application.Common.Paging.PagedResponse<DirectoryGymRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListGyms(
        [FromQuery] string? search = null, [FromQuery] string? city = null, [FromQuery] string? area = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new ListDirectoryGymsQuery(search, city, area, page, pageSize), cancellationToken);
        return this.ToActionResult(result);
    }

    /// <summary>The public profile of a listed gym; any other id is 404 <c>Directory.GymNotFound</c>. No account needed.</summary>
    [HttpGet("gyms/{gymId:guid}")]
    [ProducesResponseType<BaseResponse<DirectoryGymDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGym(Guid gymId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetDirectoryGymQuery(gymId), cancellationToken);
        return this.ToActionResult(result);
    }
}
