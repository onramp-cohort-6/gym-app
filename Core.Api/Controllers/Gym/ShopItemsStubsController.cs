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

/// <summary>M6 shop products (contract "M6 Gym shop"). Stubs; creating and updating a product are real (<c>ShopItemsController</c>).</summary>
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
}
