using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.CheckIn.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M4 the caller's check-in history (contract "M4 Check-in"). Stub.</summary>
[ApiController]
[Route("api/v1/me/check-ins")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class MyCheckInsStubsController : ControllerBase
{
    /// <summary>Cursor page of my check-ins, newest first, with the points each earned. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<MyCheckInDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<MyCheckInDto>>> GetMyCheckIns([FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(CheckInSamples.LaylaCheckIns, cursor, take));
}
