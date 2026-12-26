using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Booking.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 bookings: withdraw and cancel by the member (contract "M3 Services and booking"). Stubs; the rest is in BookingsController.</summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class BookingsStubsController : ControllerBase
{
    /// <summary>Withdraw my request; only while it is Requested. Own booking only (checked by the handler).</summary>
    [HttpPost("{id:guid}/withdraw")]
    [Stub]
    [StubErrors("Booking.NotFound", "Booking.WithdrawNotAllowed")]
    [ProducesResponseType<BaseResponse<BookingStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<BookingStateDto>> Withdraw(Guid id) => this.StubOk(new BookingStateDto(id, BookingStatus.Withdrawn));

    /// <summary>Cancel my booking: Cancelled outside BookingCancelWindowHours, otherwise CancelRequested for staff. Own booking only.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Stub]
    [StubErrors("Booking.NotFound", "Booking.CancelNotAllowed")]
    [ProducesResponseType<BaseResponse<BookingStateDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<BookingStateDto>> Cancel(Guid id)
    {
        var starts = BookingSamples.Booking(id).StartsAt;
        var status = starts - GymSamples.Now > TimeSpan.FromHours(12) ? BookingStatus.Cancelled : BookingStatus.CancelRequested;
        return this.StubOk(new BookingStateDto(id, status));
    }
}
