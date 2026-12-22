using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M3 bookings: member requests and the staff list (contract "M3 Services and booking"). Stubs.</summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class BookingsStubsController : ControllerBase
{
    /// <summary>Book a session: Requested, or Approved at once when the service needs no approval. Idempotency-Key header. Any member.</summary>
    [HttpPost]
    [Stub]
    [Idempotent]
    [StubErrors("Session.NotFound", "Booking.SessionFull", "Booking.AlreadyBooked", "Session.NotBookable")]
    [ProducesResponseType<BaseResponse<BookingCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<BookingCreatedDto>> Create(
        [FromBody] CreateBookingRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey)
    {
        var session = BookingSamples.Session(request.SessionId);
        var status = BookingSamples.Service(session.ServiceId).RequiresApproval ? BookingStatus.Requested : BookingStatus.Approved;
        return this.StubOk(new BookingCreatedDto(Guid.Parse("6a1d0003-0004-4000-8000-0000000000ff"), status, BookingSamples.Summary(session)));
    }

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

    /// <summary>Offset page of bookings; filter by status, gym-local dates, service, session, member and search.</summary>
    [HttpGet]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.BookingsManage)]
    [ProducesResponseType<BaseResponse<PagedResponse<StaffBookingDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<StaffBookingDto>>> GetBookings(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] BookingStatus? status = null,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] Guid? serviceId = null,
        [FromQuery] Guid? sessionId = null, [FromQuery] Guid? userId = null, [FromQuery] string? search = null)
    {
        var serviceName = serviceId is null ? null : BookingSamples.Service(serviceId.Value).Name;
        var rows = BookingSamples.AllBookings
            .Where(b => status is null || b.Booking.Status == status)
            .Where(b => from is null || b.Booking.LocalDate >= from)
            .Where(b => to is null || b.Booking.LocalDate <= to)
            .Where(b => serviceName is null || b.Booking.ServiceName == serviceName)
            .Where(b => sessionId is null || b.SessionId == sessionId)
            .Where(b => userId is null || b.Member.UserId == userId)
            .Where(b => search is null || b.Member.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Select(b => b.Booking)
            .OrderBy(b => b.StartsAt)
            .ToList();
        return this.StubOk(StubPaging.Offset(rows, page, pageSize));
    }

    /// <summary>Decide a booking: Approved, Rejected, Cancelled, Attended or NoShow; approval notifies the member.</summary>
    [HttpPut("{id:guid}/status")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.BookingsManage)]
    [StubErrors("Booking.NotFound", "Booking.InvalidStatusMove", "Booking.SessionFull")]
    [ProducesResponseType<BaseResponse<BookingDecisionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<BookingDecisionDto>> SetStatus(Guid id, [FromBody] SetBookingStatusRequest request) =>
        this.StubOk(new BookingDecisionDto(id, request.Status, GymSamples.Now));
}
