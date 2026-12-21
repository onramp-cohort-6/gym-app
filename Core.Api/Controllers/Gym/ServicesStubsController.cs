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

/// <summary>M3 services and their sessions (contract "M3 Services and booking", feature key <c>gym.services</c>). Stubs.</summary>
[ApiController]
[Route("api/v1/services")]
[Authorize]
[GymModule(GymModuleTag.M3)]
public sealed class ServicesStubsController : ControllerBase
{
    /// <summary>Cursor page of services with coaches and the next session; services.manage also sees inactive ones. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<ServiceListItemDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<ServiceListItemDto>>> GetServices(
        [FromQuery] ServiceKind? kind = null, [FromQuery] DateOnly? date = null, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(BookingSamples.Services.Where(s => kind is null || s.Kind == kind).Select(BookingSamples.Row).ToList(), cursor, take));

    /// <summary>One service: the list fields plus capacity, space and coaches with their titles. Any member.</summary>
    [HttpGet("{id:guid}")]
    [Stub]
    [StubErrors("Service.NotFound")]
    [ProducesResponseType<BaseResponse<ServiceDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ServiceDto>> GetService(Guid id) => this.StubOk(BookingSamples.Service(id));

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

    /// <summary>Create a service.</summary>
    [HttpPost]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
    [ProducesResponseType<BaseResponse<ServiceDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ServiceDto>> Create([FromBody] SaveServiceRequest request) =>
        this.StubOk(FromRequest(Guid.Parse("6a1d0003-0001-4000-8000-0000000000ff"), request));

    /// <summary>Update a service; it is switched off with isActive, never deleted.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ServicesManage)]
    [StubErrors("Service.NotFound")]
    [ProducesResponseType<BaseResponse<ServiceDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ServiceDto>> Update(Guid id, [FromBody] SaveServiceRequest request) => this.StubOk(FromRequest(id, request));

    private static ServiceDto FromRequest(Guid id, SaveServiceRequest r)
    {
        var existing = BookingSamples.Services.FirstOrDefault(s => s.Id == id);
        return new ServiceDto(id, r.Name, r.Kind, r.Description, r.DurationMinutes, r.Price, r.RequiresApproval, existing?.Coaches ?? [],
            existing?.NextSession, r.IsActive, r.DefaultCapacity, existing?.SpaceName, r.RequiresCoach);
    }
}
