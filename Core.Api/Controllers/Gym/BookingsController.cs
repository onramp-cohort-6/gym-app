using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.Booking.Commands.CreateBooking;
using Core.Application.Features.Booking.Commands.SetBookingStatus;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 bookings: a member asks for a place (contract "M3 Services and booking"). Staff move bookings with PUT status; the rest are still stubs.</summary>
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
}
