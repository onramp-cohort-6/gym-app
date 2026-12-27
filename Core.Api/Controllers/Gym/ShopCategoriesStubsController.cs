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

/// <summary>M6 shop categories (contract "M6 Gym shop", feature key <c>gym.shop</c>). Stubs; creating and updating a category are real (<c>ShopCategoriesController</c>).</summary>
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
}
