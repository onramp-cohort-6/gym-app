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

/// <summary>M6 shop products (contract "M6 Gym shop"). Stubs.</summary>
[ApiController]
[Route("api/v1/shop/items")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class ShopItemsStubsController : ControllerBase
{
    /// <summary>Offset page of products, filter by category; shop.manage also sees inactive ones. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<PagedResponse<ShopItemRowDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<PagedResponse<ShopItemRowDto>>> GetItems(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] Guid? categoryId = null) =>
        this.StubOk(StubPaging.Offset(ShopSamples.Items.Where(i => categoryId is null || i.CategoryId == categoryId).Select(ShopSamples.Row).ToList(),
            page, pageSize));

    /// <summary>One product with description, available quantity and reservation settings. Any member.</summary>
    [HttpGet("{id:guid}")]
    [Stub]
    [StubErrors("Shop.ItemNotFound")]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ShopItemDto>> GetItem(Guid id) => this.StubOk(ShopSamples.Find(id));

    /// <summary>Create a product; the photo is an uploaded media asset.</summary>
    [HttpPost]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [StubErrors("Shop.CategoryNotFound", "Media.NotFound")]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ShopItemDto>> Create([FromBody] SaveShopItemRequest request) =>
        this.StubOk(FromRequest(Guid.Parse("6a1d0006-0002-4000-8000-0000000000ff"), request));

    /// <summary>Update a product; it is switched off with isActive, never deleted.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [StubErrors("Shop.ItemNotFound", "Shop.CategoryNotFound", "Media.NotFound")]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ShopItemDto>> Update(Guid id, [FromBody] SaveShopItemRequest request) => this.StubOk(FromRequest(id, request));

    private static ShopItemDto FromRequest(Guid id, SaveShopItemRequest r) =>
        new(id, r.CategoryId, r.Name, r.MediaAssetId is null ? null : $"https://cdn.example.com/media/{r.MediaAssetId}.webp", r.Price, r.PointsPrice,
            !r.TrackStock || r.StockQuantity > 0, r.IsActive, r.Description, r.TrackStock ? r.StockQuantity : null, r.MaxPerReservation,
            r.ReservationValidHours, r.MemberMayCancel, r.MediaAssetId, r.TrackStock, r.StockQuantity);
}
