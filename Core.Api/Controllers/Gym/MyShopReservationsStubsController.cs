using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M6 the caller's shop reservations (contract "M6 Gym shop"). Stub.</summary>
[ApiController]
[Route("api/v1/me/shop-reservations")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class MyShopReservationsStubsController : ControllerBase
{
    /// <summary>Cursor page of my reservations: active (still to collect) or history. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<CursorPage<MyReservationDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<CursorPage<MyReservationDto>>> Get(
        [FromQuery] ReservationView view = ReservationView.Active, [FromQuery] string? cursor = null, [FromQuery] int? take = null) =>
        this.StubOk(StubPaging.Cursor(ShopSamples.LaylaView(view), cursor, take));
}
