using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Chat.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M8 partner search (contract "M8 Train together", feature key <c>gym.trainTogether</c>). Stub.</summary>
[ApiController]
[Route("api/v1/partners")]
[Authorize]
[GymModule(GymModuleTag.M8)]
public sealed class PartnersStubsController : ControllerBase
{
    /// <summary>Cursor page of members looking for a partner; filter by name, goal, level and a gym-local time (HH:mm). Any member.</summary>
    [HttpGet("search")]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<PartnerSearchRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<PartnerSearchRowDto>>> Search(
        [FromQuery] string? search = null, [FromQuery] string? goal = null, [FromQuery] ExperienceLevel? level = null,
        [FromQuery] TimeOnly? time = null, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(TrainTogetherSamples.Search
            .Where(r => search is null || r.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Where(r => level is null || r.ExperienceLevel == level)
            .Where(r => time is null || r.PreferredTimes.Any(t => t.From <= time && time < t.To))
            .ToList(), cursor, take));
}
