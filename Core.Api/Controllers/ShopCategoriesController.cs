using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Shop.Commands.CreateShopCategory;
using Core.Application.Features.Shop.Commands.UpdateShopCategory;
using Core.Application.Features.Shop.Contracts;
using Core.Application.Features.Shop.Queries.GetShopCategories;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

using Core.Application.Common.Paging;

/// <summary>M6 shop categories (contract "M6 Gym shop", feature key <c>gym.shop</c>). The list is open to any member; create and update need <c>shop.manage</c>.</summary>
[ApiController]
[Route("api/v1/shop/categories")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class ShopCategoriesController(IMediator mediator) : ControllerBase
{
    /// <summary>Active categories in order; shop.manage also sees sortOrder, isActive and inactive ones. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<ListResponse<ShopCategoryDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetShopCategoriesQuery(), cancellationToken));

    /// <summary>Create a category.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [ProducesResponseType<BaseResponse<ShopCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreateShopCategoryRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new CreateShopCategoryCommand(request.Name, request.SortOrder), cancellationToken));

    /// <summary>Rename, reorder or switch off a category; it is never deleted.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [ProducesResponseType<BaseResponse<ShopCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateShopCategoryRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new UpdateShopCategoryCommand(id, request.Name, request.SortOrder, request.IsActive), cancellationToken));
}
