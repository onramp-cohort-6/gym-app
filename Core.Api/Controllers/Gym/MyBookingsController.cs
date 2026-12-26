using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Booking.Queries.GetMyBookings;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 the caller's own bookings (contract "M3 Services and booking", feature key <c>gym.services</c>).</summary>
[ApiController]
[Route("api/v1/me/bookings")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class MyBookingsController(IMediator mediator) : ControllerBase
{
    /// <summary>Cursor page of my bookings for one view: upcoming, pending or history, with withdraw and cancel flags. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<CursorPage<MyBookingDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyBookings(
        [FromQuery] MyBookingView view = MyBookingView.Upcoming, [FromQuery] string? cursor = null, [FromQuery] int? take = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetMyBookingsQuery(view, cursor, take), cancellationToken));
}
