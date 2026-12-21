using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Comeback.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M10 Comeback rules, cases and results (contract "M10 Comeback", feature key <c>gym.comeback</c>). Stubs; notifications.manage.</summary>
[ApiController]
[Route("api/v1/comeback")]
[Authorize(Policy = PermissionCatalog.Policies.NotificationsManage)]
[GymModule(GymModuleTag.M10)]
public sealed class ComebackStubsController : ControllerBase
{
    /// <summary>Every Comeback rule of the gym.</summary>
    [HttpGet("rules")]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<ComebackRuleDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<ComebackRuleDto>>> GetRules() =>
        this.StubOk(new ListResponse<ComebackRuleDto>(ComebackSamples.Rules));

    /// <summary>Create a rule.</summary>
    [HttpPost("rules")]
    [Stub]
    [StubErrors("Comeback.InvalidRule")]
    [ProducesResponseType<BaseResponse<ComebackRuleDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ComebackRuleDto>> CreateRule([FromBody] SaveComebackRuleRequest request) =>
        this.StubOk(FromRequest(Guid.Parse("6a1d0010-0001-4000-8000-0000000000ff"), request));

    /// <summary>Update a rule; it is switched off with isEnabled.</summary>
    [HttpPut("rules/{id:guid}")]
    [Stub]
    [StubErrors("Comeback.RuleNotFound", "Comeback.InvalidRule")]
    [ProducesResponseType<BaseResponse<ComebackRuleDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ComebackRuleDto>> UpdateRule(Guid id, [FromBody] SaveComebackRuleRequest request) =>
        this.StubOk(FromRequest(id, request));

    /// <summary>Offset page of detected members, newest first; filter by status and rule.</summary>
    [HttpGet("cases")]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<ComebackCaseDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<ComebackCaseDto>>> GetCases(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] ComebackCaseStatus? status = null, [FromQuery] Guid? ruleId = null) =>
        this.StubOk(StubPaging.Offset(ComebackSamples.Cases
            .Where(c => status is null || c.Status == status)
            .Where(c => ruleId is null || ruleId == ComebackSamples.Regulars.Id)
            .ToList(), page, pageSize));

    /// <summary>Approve 1 to 500 pending cases; about holdoutPercent of them are held out at random and get no message.</summary>
    [HttpPost("cases/approve")]
    [Stub]
    [StubErrors("ComebackCase.NotFound", "Comeback.CaseNotPending")]
    [ProducesResponseType<BaseResponse<ComebackApprovalDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ComebackApprovalDto>> Approve([FromBody] ApproveComebackCasesRequest request)
    {
        var holdout = (int)Math.Round(request.CaseIds.Count * ComebackSamples.Regulars.HoldoutPercent / 100m);
        return this.StubOk(new ComebackApprovalDto(request.CaseIds.Count, request.CaseIds.Count - holdout, holdout));
    }

    /// <summary>Reject pending cases; no message is sent.</summary>
    [HttpPost("cases/reject")]
    [Stub]
    [StubErrors("ComebackCase.NotFound", "Comeback.CaseNotPending")]
    [ProducesResponseType<BaseResponse<ComebackRejectionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ComebackRejectionDto>> Reject([FromBody] RejectComebackCasesRequest request) =>
        this.StubOk(new ComebackRejectionDto(request.CaseIds.Count));

    /// <summary>Treatment against holdout: totals, returned, still tracking and the 14-day return rate; filter by rule and approval date.</summary>
    [HttpGet("results")]
    [Stub]
    [ProducesResponseType<BaseResponse<ComebackResultsDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ComebackResultsDto>> GetResults(
        [FromQuery] Guid? ruleId = null, [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null) =>
        this.StubOk(ComebackSamples.Results);

    private static ComebackRuleDto FromRequest(Guid id, SaveComebackRuleRequest r) =>
        new(id, r.Name, r.InactiveDays, r.MinStreakWeeks, r.LookbackDays, r.CooldownDays, r.MessageTemplate, r.HoldoutPercent, r.IsEnabled);
}
