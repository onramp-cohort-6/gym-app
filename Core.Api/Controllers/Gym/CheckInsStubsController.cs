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

/// <summary>M4 check-in (contract "M4 Check-in", feature key <c>gym.checkIn</c>). Stubs.</summary>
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

    /// <summary>Check in with the gym QR and my location; returns points, the week and new badges. Idempotency-Key header. Any member.</summary>
    [HttpPost]
    [Stub]
    [Idempotent]
    [StubErrors("CheckIn.LocationDenied", "CheckIn.TooFar", "CheckIn.QrInvalid", "CheckIn.AlreadyToday")]
    [ProducesResponseType<BaseResponse<CheckInResultDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CheckInResultDto>> CheckIn(
        [FromBody] CreateCheckInRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey) =>
        this.StubOk(CheckInSamples.Accepted);

    /// <summary>Offset page of check-ins between two gym-local dates; filter by member, status and method.</summary>
    [HttpGet]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
    [ProducesResponseType<BaseResponse<PagedResponse<StaffCheckInDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<StaffCheckInDto>>> GetCheckIns(
        [FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        [FromQuery] Guid? userId = null, [FromQuery] CheckInStatus? status = null, [FromQuery] CheckInMethod? method = null) =>
        this.StubOk(StubPaging.Offset(CheckInSamples.Staff
            .Where(c => c.LocalDate >= from && c.LocalDate <= to)
            .Where(c => userId is null || c.UserId == userId)
            .Where(c => status is null || c.Status == status)
            .Where(c => method is null || c.Method == method)
            .ToList(), page, pageSize));

    /// <summary>Enter a check-in for a member (from the member lookup) on a gym-local date, with a reason; it is logged.</summary>
    [HttpPost("corrections")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
    [StubErrors("Member.NotFound", "CheckIn.AlreadyToday", "CheckIn.DateInFuture")]
    [ProducesResponseType<BaseResponse<CheckInCorrectionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CheckInCorrectionDto>> Correct([FromBody] CheckInCorrectionRequest request) =>
        this.StubOk(new CheckInCorrectionDto(Guid.Parse("6a1d0004-0001-4000-8000-0000000001ff"), request.LocalDate, CheckInMethod.StaffCorrection, 10));
}
