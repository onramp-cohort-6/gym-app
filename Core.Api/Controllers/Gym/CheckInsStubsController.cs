using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.CheckIn.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M4 check-in (contract "M4 Check-in", feature key <c>gym.checkIn</c>). Stub; the other check-in routes are real (<c>CheckInsController</c>).</summary>
[ApiController]
[Route("api/v1/check-ins")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class CheckInsStubsController : ControllerBase
{
    /// <summary>Whether I checked in today (and when), plus the gym location and radius. Any member.</summary>
    [HttpGet("status")]
    [Stub]
    [ProducesResponseType<BaseResponse<CheckInStatusDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CheckInStatusDto>> GetStatus() => this.StubOk(CheckInSamples.Status);
}
