using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 the caller's bookings (contract "M3 Services and booking"). Stub.</summary>
[ApiController]
[Route("api/v1/me/bookings")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class MyBookingsStubsController : ControllerBase
{
    /// <summary>Cursor page of my bookings for one view: upcoming, pending or history, with withdraw and cancel flags. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<MyBookingDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<MyBookingDto>>> GetMyBookings(
        [FromQuery] MyBookingView view = MyBookingView.Upcoming, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(BookingSamples.MyView(view), cursor, take));
}
