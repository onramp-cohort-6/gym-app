using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Reports.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M9 report cases for staff (contract "M9 Reports and cases"). Stubs; moderation.manage.</summary>
[ApiController]
[Route("api/v1/report-cases")]
[Authorize(Policy = PermissionCatalog.Policies.ModerationManage)]
[GymModule(GymModuleTag.M9)]
public sealed class ReportCasesStubsController : ControllerBase
{
    /// <summary>Offset page of cases, oldest open first; filter by status and target type.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<ReportCaseRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<ReportCaseRowDto>>> GetCases(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] ReportCaseStatus? status = null,
        [FromQuery] ReportTargetType? targetType = null) =>
        this.StubOk(StubPaging.Offset(ReportSamples.Cases
            .Where(c => status is null || c.Status == status)
            .Where(c => targetType is null || c.TargetType == targetType)
            .Select(ReportSamples.Row)
            .ToList(), page, pageSize));

    /// <summary>One case: the list fields plus the content as it is now, every report and every action.</summary>
    [HttpGet("{id:guid}")]
    [Stub]
    [StubErrors("ReportCase.NotFound")]
    [ProducesResponseType<BaseResponse<ReportCaseDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReportCaseDto>> GetCase(Guid id) => this.StubOk(ReportSamples.Case(id));

    /// <summary>Act on a case: hide, remove, restore and warn resolve it, Dismiss dismisses it, Note puts it in review.</summary>
    [HttpPost("{id:guid}/actions")]
    [Stub]
    [StubErrors("ReportCase.NotFound", "ReportCase.ActionNotApplicable")]
    [ProducesResponseType<BaseResponse<ReportCaseActionResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReportCaseActionResultDto>> Act(Guid id, [FromBody] ReportCaseActionRequest request)
    {
        var status = request.Action switch
        {
            ModerationActionType.Dismiss => ReportCaseStatus.Dismissed,
            ModerationActionType.Note => ReportCaseStatus.InReview,
            _ => ReportCaseStatus.Resolved,
        };
        return this.StubOk(new ReportCaseActionResultDto(id, status,
            new ModerationActionDto(request.Action, GymSamples.Maya.DisplayName, request.Note, GymSamples.Now)));
    }
}
