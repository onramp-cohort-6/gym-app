using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Points.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M4 the gym's point rules (contract "M4 Points, levels and leaderboards"). Stubs; points.rules.manage.</summary>
[ApiController]
[Route("api/v1/point-rules")]
[Authorize(Policy = PermissionCatalog.Policies.PointsRulesManage)]
[GymModule(GymModuleTag.M4)]
public sealed class PointRulesStubsController : ControllerBase
{
    /// <summary>Every point rule with its points and switch.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<PointRuleDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<PointRuleDto>>> GetRules() => this.StubOk(new ListResponse<PointRuleDto>(PointsSamples.Rules));

    /// <summary>Change a rule's points or switch it on or off.</summary>
    [HttpPut("{code}")]
    [Stub]
    [StubErrors("PointRule.NotFound")]
    [ProducesResponseType<BaseResponse<PointRuleDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PointRuleDto>> Update(string code, [FromBody] UpdatePointRuleRequest request) =>
        this.StubOk(new PointRuleDto(code, request.Points, request.IsEnabled));
}
