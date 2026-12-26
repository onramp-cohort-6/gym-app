using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 the staff timetable (contract "M3 Services and booking"). Stubs; services.manage.</summary>
[ApiController]
[Route("api/v1/sessions")]
[Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
[GymModule(GymModuleTag.M3)]
public sealed class SessionsStubsController : ControllerBase
{
    /// <summary>Sessions between two gym-local dates (at most 31 days, not paged); filter by service, coach, space and status.</summary>
    [HttpGet]
    [Stub]
    [StubErrors("Session.RangeTooLong")]
    [ProducesResponseType<BaseResponse<ListResponse<StaffSessionDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<StaffSessionDto>>> GetSessions(
        [FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to, [FromQuery] Guid? serviceId = null,
        [FromQuery] Guid? coachUserId = null, [FromQuery] Guid? spaceId = null, [FromQuery] SessionStatus? status = null)
    {
        var spaceName = BookingSamples.Spaces.FirstOrDefault(s => s.Id == spaceId)?.Name;
        return this.StubOk(new ListResponse<StaffSessionDto>(BookingSamples.Sessions(from, to, serviceId, coachUserId)
            .Where(s => spaceId is null || s.SpaceName == spaceName)
            .Where(s => status is null || s.Status == status)
            .ToList()));
    }

    /// <summary>Move one session (date, time, coach, space, capacity); its bookings stay. Optionally notify the booked members.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [StubErrors("Session.NotFound", "Session.OutsideCoachHours", "Session.CoachTimeOff", "Session.CoachBusy", "Session.SpaceBusy", "Session.InPast")]
    [ProducesResponseType<BaseResponse<StaffSessionDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<StaffSessionDto>> Update(Guid id, [FromBody] UpdateSessionRequest request)
    {
        var s = BookingSamples.Session(id);
        var starts = new DateTimeOffset(request.LocalDate.ToDateTime(request.StartTime), TimeSpan.FromHours(2)).ToUniversalTime();
        return this.StubOk(s with
        {
            Id = id,
            StartsAt = starts,
            EndsAt = starts + (s.EndsAt - s.StartsAt),
            LocalDate = request.LocalDate,
            LocalStartTime = request.StartTime,
            Capacity = request.Capacity ?? s.Capacity,
        });
    }

    /// <summary>Cancel one session and its bookings; optionally notify the members.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Stub]
    [StubErrors("Session.NotFound", "Session.AlreadyCancelled")]
    [ProducesResponseType<BaseResponse<SessionCancelledDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<SessionCancelledDto>> Cancel(Guid id, [FromBody] CancelSessionRequest request) =>
        this.StubOk(new SessionCancelledDto(id, SessionStatus.Cancelled, BookingSamples.Session(id).BookedCount));
}
