using Core.Api.Common.Responses;
using Core.Api.Idempotency;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

using Core.Application.Common.Paging;

/// <summary>M6 shop reservations: member reservations and the counter (contract "M6 Gym shop"). Stubs.</summary>
[ApiController]
[Route("api/v1/shop/reservations")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class ShopReservationsStubsController : ControllerBase
{
    /// <summary>Reserve a product to collect at the counter, paying there or with points now. Idempotency-Key header. Any member.</summary>
    [HttpPost]
    [Stub]
    [Idempotent]
    [StubErrors("Shop.ItemNotFound", "Shop.OutOfStock", "Shop.QuantityAboveMax", "Shop.InsufficientPoints", "Shop.PointsNotAccepted")]
    [ProducesResponseType<BaseResponse<ReservationCreatedDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReservationCreatedDto>> Reserve(
        [FromBody] CreateReservationRequest request, [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey)
    {
        var item = ShopSamples.Find(request.ItemId);
        var points = request.PayWith == PayWith.Points ? (item.PointsPrice ?? 0) * request.Quantity : 0;
        var due = request.PayWith == PayWith.Counter ? item.Price * request.Quantity : 0.00m;
        return this.StubOk(new ReservationCreatedDto(Guid.Parse("6a1d0006-0003-4000-8000-0000000000ff"), "R-0044", ReservationStatus.Reserved,
            GymSamples.Now, GymSamples.Now.AddHours(item.ReservationValidHours), points, due, ShopSamples.LaylaBalance - points));
    }

    /// <summary>Offset page of reservations for the counter, filter by status.</summary>
    [HttpGet]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopFulfil)]
    [ProducesResponseType<BaseResponse<PagedResponse<StaffReservationDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<StaffReservationDto>>> GetReservations(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] ReservationStatus? status = null) =>
        this.StubOk(StubPaging.Offset(ShopSamples.All.Where(r => status is null || r.Status == status).ToList(), page, pageSize));

    /// <summary>
    /// Cancel a reservation; points paid are returned. The member (own, when the product allows it) or shop.fulfil (checked by the
    /// handler); balance is set only for the member.
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    [Stub]
    [StubErrors("Shop.ReservationNotFound", "Shop.CancelNotAllowed", "Shop.ReservationNotOpen")]
    [ProducesResponseType<BaseResponse<ReservationCancelledDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReservationCancelledDto>> Cancel(Guid id)
    {
        var r = ShopSamples.Reservation(id);
        return this.StubOk(new ReservationCancelledDto(id, ReservationStatus.Cancelled, r.PointsSpent, ShopSamples.LaylaBalance + r.PointsSpent));
    }

    /// <summary>Hand the reservation over at the counter.</summary>
    [HttpPost("{id:guid}/fulfil")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopFulfil)]
    [StubErrors("Shop.ReservationNotFound", "Shop.ReservationNotOpen")]
    [ProducesResponseType<BaseResponse<ReservationFulfilledDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ReservationFulfilledDto>> Fulfil(Guid id) =>
        this.StubOk(new ReservationFulfilledDto(id, ReservationStatus.Collected, GymSamples.Now));
}
