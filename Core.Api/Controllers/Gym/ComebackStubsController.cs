using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Comeback.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M10 Comeback approval and results (M10.6-B). Stubs; rules and cases are in <see cref="ComebackController"/>.</summary>
[ApiController]
[Route("api/v1/comeback")]
[Authorize(Policy = PermissionCatalog.Policies.NotificationsManage)]
[GymModule(GymModuleTag.M10)]
public sealed class ComebackStubsController : ControllerBase
{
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
}
