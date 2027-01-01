using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Application.Features.Shop.Commands.CancelShopReservation;
using Core.Application.Features.Shop.Commands.CreateShopReservation;
using Core.Application.Features.Shop.Commands.FulfilShopReservation;
using Core.Application.Features.Shop.Queries.GetShopReservations;
using Core.Domain.Identity;
using Core.Application.Features.Shop.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M6 shop reservations: a member reserves a product (contract "M6 Gym shop"). the counter queue, fulfil and cancel.</summary>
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

    /// <summary>Cancel a reservation: a member their own when the product allows it, staff with shop.fulfil any. Stock goes back and points paid are returned.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<BaseResponse<ReservationCancelledDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new CancelShopReservationCommand(id), cancellationToken));

    /// <summary>Offset page of the gym's reservations for the counter, open ones first. <c>shop.fulfil</c>.</summary>
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Policies.ShopFulfil)]
    [ProducesResponseType<BaseResponse<PagedResponse<StaffReservationDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReservations(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] ReservationStatus? status = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetShopReservationsQuery(status, page, pageSize), cancellationToken));

    /// <summary>Hand the reservation over at the counter; the member is told. <c>shop.fulfil</c>.</summary>
    [HttpPost("{id:guid}/fulfil")]
    [Authorize(Policy = PermissionCatalog.Policies.ShopFulfil)]
    [ProducesResponseType<BaseResponse<ReservationFulfilledDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Fulfil(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new FulfilShopReservationCommand(id), cancellationToken));
}
