using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Features.Shop.Commands.SaveShopItem;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

/// <summary>M6 shop products (contract "M6 Gym shop", feature key <c>gym.shop</c>). Create and update need <c>shop.manage</c>; the product list and detail are still stubs (<c>ShopItemsStubsController</c>).</summary>
[ApiController]
[Route("api/v1/shop/items")]
[Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
[GymModule(GymModuleTag.M6)]
public sealed class ShopItemsController(IMediator mediator) : ControllerBase
{
    /// <summary>Create a product; the photo is an uploaded media asset.</summary>
    [HttpPost]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] SaveShopItemRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new SaveShopItemCommand(null, request), cancellationToken));

    /// <summary>Update a product; it is switched off with isActive, never deleted.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveShopItemRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new SaveShopItemCommand(id, request), cancellationToken));
}
