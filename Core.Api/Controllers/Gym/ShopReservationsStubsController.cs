using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M6 shop reservations: member reservations and the counter (contract "M6 Gym shop"). Stubs, except reserving and the member cancel (see ShopReservationsController).</summary>
[ApiController]
[Route("api/v1/shop/reservations")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class ShopReservationsStubsController : ControllerBase
{
    /// <summary>Offset page of reservations for the counter, filter by status.</summary>
    [HttpGet]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopFulfil)]
    [ProducesResponseType<BaseResponse<PagedResponse<StaffReservationDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<StaffReservationDto>>> GetReservations(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] ReservationStatus? status = null) =>
        this.StubOk(StubPaging.Offset(ShopSamples.All.Where(r => status is null || r.Status == status).ToList(), page, pageSize));

    /// <summary>Hand the reservation over at the counter.</summary>
    [HttpPost("{id:guid}/fulfil")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopFulfil)]
    [StubErrors("Shop.ReservationNotFound", "Shop.ReservationNotOpen")]
    [ProducesResponseType<BaseResponse<ReservationFulfilledDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReservationFulfilledDto>> Fulfil(Guid id) =>
        this.StubOk(new ReservationFulfilledDto(id, ReservationStatus.Collected, GymSamples.Now));
}
