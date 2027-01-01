using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.CheckIn.Commands.CorrectCheckIn;
using Core.Application.Features.CheckIn.Commands.CreateCheckIn;
using Core.Application.Features.CheckIn.Contracts;
using Core.Application.Features.CheckIn.Queries.GetCheckInStatus;
using Core.Application.Features.CheckIn.Queries.GetStaffCheckIns;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Core.Api.Controllers;

/// <summary>
/// M4 check-in (contract "M4 Check-in", feature key <c>gym.checkIn</c>).
/// </summary>
[ApiController]
[Route("api/v1/check-ins")]
[Authorize]
[GymModule(GymModuleTag.M4)]
public sealed class CheckInsController(IMediator mediator) : ControllerBase
{
    /// <summary>Whether I checked in today (and when), plus the gym location and radius. Any member.</summary>
    [HttpGet("status")]
    [ProducesResponseType<BaseResponse<CheckInStatusDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new GetCheckInStatusQuery(), cancellationToken));

    /// <summary>Check in with the gym QR and my location; returns the check-in, the week and new badges. Idempotency-Key header. Any member.</summary>
    [HttpPost]
    [Idempotent]
    [ProducesResponseType<BaseResponse<CheckInResultDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckIn(
        [FromBody] CreateCheckInRequest request,
        [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
        CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new CreateCheckInCommand(request.QrToken, request.Latitude, request.Longitude), cancellationToken));

    /// <summary>Offset page of check-ins between two gym-local dates; filter by member, status and method.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
    [ProducesResponseType<BaseResponse<Core.Application.Common.Paging.PagedResponse<StaffCheckInDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCheckIns(
        [FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        [FromQuery] Guid? userId = null, [FromQuery] CheckInStatus? status = null, [FromQuery] CheckInMethod? method = null,
        CancellationToken cancellationToken = default)
        => this.ToActionResult(await mediator.Send(new GetStaffCheckInsQuery(from, to, page, pageSize, userId, status, method), cancellationToken));

    /// <summary>Enter a check-in for a member (from the member lookup) on a gym-local date, with a reason; it is logged.</summary>
    [HttpPost("corrections")]
    [Authorize(Policy = PermissionCatalog.Policies.CheckInManage)]
    [ProducesResponseType<BaseResponse<CheckInCorrectionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Correct([FromBody] CheckInCorrectionRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new CorrectCheckInCommand(request.UserId, request.LocalDate, request.Reason), cancellationToken));
}
