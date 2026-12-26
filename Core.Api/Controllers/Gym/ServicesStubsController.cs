using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Booking.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Core.Api.Controllers.Gym;

/// <summary>M3 the sessions of a service (contract "M3 Services and booking", feature key <c>gym.services</c>). Stub until M3.4-B.</summary>
[ApiController]
[Route("api/v1/services")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class ServicesStubsController : ControllerBase
{
    /// <summary>Sessions of a service between two gym-local dates (at most 31 days, not paged), with my booking. Any member.</summary>
    [HttpGet("{id:guid}/sessions")]
    [Stub]
    [StubErrors("Service.NotFound", "Session.RangeTooLong")]
    [ProducesResponseType<BaseResponse<ListResponse<ServiceSessionDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<ServiceSessionDto>>> GetSessions(
        Guid id, [FromQuery, BindRequired] DateOnly from, [FromQuery, BindRequired] DateOnly to, [FromQuery] Guid? coachUserId = null)
    {
        var serviceId = BookingSamples.Services.Any(s => s.Id == id) ? id : BookingSamples.Services[0].Id;
        return this.StubOk(new ListResponse<ServiceSessionDto>(
            BookingSamples.Sessions(from, to, serviceId, coachUserId).Select(BookingSamples.ForMember).ToList()));
    }
}
