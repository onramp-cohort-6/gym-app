using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Challenges.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M5 challenges (contract "M5 Challenges"). Stubs.</summary>
[ApiController]
[Route("api/v1/challenges")]
[Authorize]
[GymModule(GymModuleTag.M5)]
public sealed class ChallengesStubsController : ControllerBase
{
    /// <summary>Challenges with a joined flag per row; status Active or Ended, and Draft for staff (checked by the handler).</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<ChallengeListItemDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<ChallengeListItemDto>>> GetChallenges([FromQuery] ChallengeStatus? status = null) =>
        this.StubOk(new ListResponse<ChallengeListItemDto>(
            ChallengeSamples.All.Where(c => status is null || c.Status == status).Select(ChallengeSamples.Row).ToList()));

    /// <summary>One challenge: dates, description, top-3 rewards, my score and rank.</summary>
    [HttpGet("{id:guid}")]
    [Stub]
    [ProducesResponseType<BaseResponse<ChallengeDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ChallengeDto>> GetChallenge(Guid id) => this.StubOk(Find(id));

    /// <summary>Join; idempotent.</summary>
    [HttpPut("{id:guid}/participation")]
    [Stub]
    [StubErrors("Challenge.NotActive")]
    [ProducesResponseType<BaseResponse<ChallengeParticipationDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ChallengeParticipationDto>> Join(Guid id) =>
        this.StubOk(new ChallengeParticipationDto(id, true, GymSamples.Now));

    /// <summary>Leave while the challenge is active; idempotent.</summary>
    [HttpDelete("{id:guid}/participation")]
    [Stub]
    [ProducesResponseType<BaseResponse<ChallengeParticipationDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ChallengeParticipationDto>> Leave(Guid id) =>
        this.StubOk(new ChallengeParticipationDto(id, false, null));

    /// <summary>Standings, cursor page: check-in count and rank; members with ShowOnLeaderboard off are hidden.</summary>
    [HttpGet("{id:guid}/standings")]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<ChallengeStandingDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<ChallengeStandingDto>>> GetStandings(Guid id, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(ChallengeSamples.Standings, cursor, take));

    /// <summary>Create a draft: title, description, dates, cover mediaAssetId, rewards for ranks 1 to 3 (bonus over 30). Metric fixed to CheckIns.</summary>
    [HttpPost]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ChallengesManage)]
    [ProducesResponseType<BaseResponse<ChallengeDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ChallengeDto>> Create([FromBody] CreateChallengeRequest request) =>
        this.StubOk(new ChallengeDto(Guid.Parse("6a1d0005-0001-4000-8000-0000000000ff"), request.Title, request.Description, request.CoverMediaAssetId, null,
            ChallengeMetric.CheckIns, request.StartsAt, request.EndsAt, ChallengeStatus.Draft, 0, false, request.Rewards, null, null));

    /// <summary>Update a challenge; dates and rewards are locked once Active.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ChallengesManage)]
    [ProducesResponseType<BaseResponse<ChallengeDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ChallengeDto>> Update(Guid id, [FromBody] UpdateChallengeRequest request) =>
        this.StubOk(Find(id) with
        {
            Title = request.Title, Description = request.Description, StartsAt = request.StartsAt, EndsAt = request.EndsAt,
            CoverMediaAssetId = request.CoverMediaAssetId, Rewards = request.Rewards,
        });

    /// <summary>Publish: Draft to Active.</summary>
    [HttpPost("{id:guid}/publish")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ChallengesManage)]
    [ProducesResponseType<BaseResponse<ChallengeDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ChallengeDto>> Publish(Guid id) => this.StubOk(Find(id) with { Status = ChallengeStatus.Active });

    /// <summary>Delete a challenge; Draft only.</summary>
    [HttpDelete("{id:guid}")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ChallengesManage)]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> Delete(Guid id) => this.StubOk();

    private static ChallengeDto Find(Guid id) => ChallengeSamples.All.FirstOrDefault(c => c.Id == id) ?? ChallengeSamples.December with { Id = id };
}
