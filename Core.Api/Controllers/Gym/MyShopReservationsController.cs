using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;
using Core.Application.Features.Shop.Queries.GetMyShopReservations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M6 the caller's shop reservations (contract "M6 Gym shop").</summary>
[ApiController]
[Route("api/v1/me/shop-reservations")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class MyShopReservationsController(IMediator mediator) : ControllerBase
{
    /// <summary>Cursor page of my reservations: active (still to collect) or history, newest first. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<CursorPage<MyReservationDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        [FromQuery] ReservationView view = ReservationView.Active, [FromQuery] string? cursor = null, [FromQuery] int? take = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetMyShopReservationsQuery(view, cursor, take), cancellationToken));
}
