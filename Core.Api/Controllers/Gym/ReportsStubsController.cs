using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Application.Features.Reports.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M9 member reports (contract "M9 Reports and cases", feature key <c>gym.reports</c>). Stub.</summary>
[ApiController]
[Route("api/v1/reports")]
[Authorize]
[GymModule(GymModuleTag.M9)]
public sealed class ReportsStubsController : ControllerBase
{
    /// <summary>Report a post, comment or message; a second report on the same item joins the open case. Any member.</summary>
    [HttpPost]
    [Stub]
    [StubErrors("Report.TargetNotFound", "Report.AlreadyReported")]
    [ProducesResponseType<BaseResponse<ReportCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReportCreatedDto>> Create([FromBody] CreateReportRequest request) =>
        this.StubOk(new ReportCreatedDto(Guid.Parse("6a1d0009-0002-4000-8000-0000000000ff"), Guid.Parse("6a1d0009-0001-4000-8000-000000000001")));
}
