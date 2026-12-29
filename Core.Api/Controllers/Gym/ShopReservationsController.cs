using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.Shop.Commands.CancelShopReservation;
using Core.Application.Features.Shop.Commands.CreateShopReservation;
using Core.Application.Features.Shop.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M6 shop reservations: a member reserves a product (contract "M6 Gym shop"). Cancel is a member action for now; the counter routes are still stubs.</summary>
[ApiController]
[Route("api/v1/shop/reservations")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class ShopReservationsController(IMediator mediator) : ControllerBase
{
    /// <summary>Reserve a product to collect at the counter, paying there or with points now (stock goes down at once). Idempotency-Key header. Any member.</summary>
    [HttpPost]
    [Idempotent]
    [ProducesResponseType<BaseResponse<ReservationCreatedDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reserve(
        [FromBody] CreateReservationRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
        CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CreateShopReservationCommand(request), cancellationToken));

    /// <summary>Cancel my own reservation when the product allows it: the stock goes back and the points paid are returned.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<BaseResponse<ReservationCancelledDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CancelShopReservationCommand(id), cancellationToken));
}
