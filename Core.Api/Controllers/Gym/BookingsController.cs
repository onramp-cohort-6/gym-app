using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.Booking.Commands.CancelBooking;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Commands.SetBookingStatus;
using Core.Application.Features.Booking.Commands.WithdrawBooking;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetBookings;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M3 bookings: a member asks for a place (contract "M3 Services and booking"). Members withdraw and cancel their own; staff list and move bookings.</summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class BookingsController(IMediator mediator) : ControllerBase
{
    /// <summary>Book a session: Requested, or Approved at once when the service needs no approval. Idempotency-Key header. Any member.</summary>
    [HttpPost]
    [Idempotent]
    [ProducesResponseType<BaseResponse<BookingCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBookingRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateBookingCommand(request), cancellationToken));

    /// <summary>Move a booking to a new status (the allowed moves are in the contract); approval, rejection and a staff cancel call the notifier.</summary>
    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = PermissionCatalog.Policies.BookingsManage)]
    [ProducesResponseType<BaseResponse<BookingDecisionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetBookingStatusRequest request, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new SetBookingStatusCommand(id, request), cancellationToken));

    /// <summary>Offset page of bookings; filter by status, gym-local dates, service, session, member and search. Requested first (not started, oldest request first).</summary>
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Policies.BookingsManage)]
    [ProducesResponseType<BaseResponse<PagedResponse<StaffBookingDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBookings(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] BookingStatus? status = null,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] Guid? serviceId = null,
        [FromQuery] Guid? sessionId = null, [FromQuery] Guid? userId = null, [FromQuery] string? search = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetBookingsQuery(page, pageSize, status, from, to, serviceId, sessionId, userId, search), cancellationToken));

    /// <summary>Withdraw my request; only while it is Requested and the session has not started. Own booking only.</summary>
    [HttpPost("{id:guid}/withdraw")]
    [ProducesResponseType<BaseResponse<BookingStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Withdraw(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new WithdrawBookingCommand(id), cancellationToken));

    /// <summary>Cancel my booking: Cancelled outside BookingCancelWindowHours, otherwise CancelRequested for staff. Own booking only.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<BaseResponse<BookingStateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CancelBookingCommand(id), cancellationToken));
}
