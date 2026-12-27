using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Shop.Commands.CreateShopCategory;
using Core.Application.Features.Shop.Commands.UpdateShopCategory;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

/// <summary>M6 shop categories (contract "M6 Gym shop", feature key <c>gym.shop</c>). Create and update need <c>shop.manage</c>; the list is still a stub (<c>ShopCategoriesStubsController</c>).</summary>
[ApiController]
[Route("api/v1/shop/categories")]
[Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
[GymModule(GymModuleTag.M6)]
public sealed class ShopCategoriesController(IMediator mediator) : ControllerBase
{
    /// <summary>Create a category.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<ShopCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] CreateShopCategoryRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new CreateShopCategoryCommand(request.Name, request.SortOrder), cancellationToken));

    /// <summary>Rename, reorder or switch off a category; it is never deleted.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<BaseResponse<ShopCategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateShopCategoryRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new UpdateShopCategoryCommand(id, request.Name, request.SortOrder, request.IsActive), cancellationToken));
}
