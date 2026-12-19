using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Core.Application.Features.Gyms.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>
/// M3 coaches, their weekly hours and time off (contract "M3 Services and booking"). Stubs. The "Who" cells combine
/// permissions (services.manage or availability.manage, own hours), so these are plain [Authorize] and the handler checks.
/// </summary>
[ApiController]
[Route("api/v1/coaches")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class CoachesStubsController : ControllerBase
{
    /// <summary>Coaches of the gym. Needs services.manage or availability.manage (checked by the handler).</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<MemberRef>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<MemberRef>>> GetCoaches() =>
        this.StubOk(new ListResponse<MemberRef>(BookingSamples.Coaches.Select(c => c.Ref).ToList()));

    /// <summary>A coach's weekly hours and time off. availability.manage for own hours, else services.manage (checked by the handler).</summary>
    [HttpGet("{userId:guid}/availability")]
    [Stub]
    [StubErrors("Member.NotFound", "Availability.NotAllowed")]
    [ProducesResponseType<BaseResponse<CoachAvailabilityDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CoachAvailabilityDto>> GetAvailability(Guid userId) => this.StubOk(BookingSamples.HadiAvailability);

    /// <summary>Replace a coach's weekly hours. Same rule as reading them.</summary>
    [HttpPut("{userId:guid}/availability")]
    [Stub]
    [StubErrors("Availability.InvalidRange", "Availability.Overlap")]
    [ProducesResponseType<BaseResponse<WeeklyAvailabilityDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<WeeklyAvailabilityDto>> SetAvailability(Guid userId, [FromBody] WeeklyAvailabilityDto request) =>
        this.StubOk(request);

    /// <summary>Add time off for a coach. Same rule as reading the hours.</summary>
    [HttpPost("{userId:guid}/time-off")]
    [Stub]
    [StubErrors("TimeOff.InvalidRange")]
    [ProducesResponseType<BaseResponse<TimeOffDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<TimeOffDto>> AddTimeOff(Guid userId, [FromBody] CreateTimeOffRequest request) =>
        this.StubOk(new TimeOffDto(Guid.Parse("6a1d0003-0006-4000-8000-0000000000ff"), request.StartsAt, request.EndsAt, request.Reason));

    /// <summary>Remove a time-off entry. Same rule as reading the hours.</summary>
    [HttpDelete("{userId:guid}/time-off/{id:guid}")]
    [Stub]
    [StubErrors("TimeOff.NotFound")]
    [ProducesResponseType<BaseResponse>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse> RemoveTimeOff(Guid userId, Guid id) => this.StubOk();
}
