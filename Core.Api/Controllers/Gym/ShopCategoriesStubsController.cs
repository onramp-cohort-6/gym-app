using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Api.Stubs;
using Core.Api.Stubs.Samples;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Core.Api.Controllers.Gym;

/// <summary>M6 shop categories (contract "M6 Gym shop", feature key <c>gym.shop</c>). Stubs.</summary>
[ApiController]
[Route("api/v1/shop/categories")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class ShopCategoriesStubsController : ControllerBase
{
    /// <summary>Active categories in order; shop.manage also sees sortOrder, isActive and inactive ones. Any member.</summary>
    [HttpGet]
    [Stub]
    [ProducesResponseType<BaseResponse<ListResponse<ShopCategoryDto>>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ListResponse<ShopCategoryDto>>> GetCategories() =>
        this.StubOk(new ListResponse<ShopCategoryDto>(ShopSamples.Categories));

    /// <summary>Create a category.</summary>
    [HttpPost]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [StubErrors("Shop.CategoryNameTaken")]
    [ProducesResponseType<BaseResponse<ShopCategoryDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ShopCategoryDto>> Create([FromBody] CreateShopCategoryRequest request) =>
        this.StubOk(new ShopCategoryDto(Guid.Parse("6a1d0006-0001-4000-8000-0000000000ff"), request.Name, request.SortOrder, true));

    /// <summary>Rename, reorder or switch off a category; it is never deleted.</summary>
    [HttpPut("{id:guid}")]
    [Stub]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [StubErrors("Shop.CategoryNotFound", "Shop.CategoryNameTaken")]
    [ProducesResponseType<BaseResponse<ShopCategoryDto>>(StatusCodes.Status200OK)]
    public ActionResult<BaseResponse<ShopCategoryDto>> Update(Guid id, [FromBody] UpdateShopCategoryRequest request) =>
        this.StubOk(new ShopCategoryDto(id, request.Name, request.SortOrder, request.IsActive));
}
