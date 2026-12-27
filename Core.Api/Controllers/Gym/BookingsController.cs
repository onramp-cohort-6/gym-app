using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.Booking.Commands.CancelBooking;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Commands.WithdrawBooking;
using Core.Application.Features.Booking.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 bookings: a member asks for a place (contract "M3 Services and booking"). The other booking routes are still stubs.</summary>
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
