using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Core.Api.Common.Mapping;
using Core.Api.Common.Responses;
using Core.Api.OpenApi;
using Core.Application.Common.Paging;
using Core.Application.Features.Shop.Commands.SaveShopItem;
using Core.Application.Features.Shop.Contracts;
using Core.Application.Features.Shop.Queries.GetShopItem;
using Core.Application.Features.Shop.Queries.GetShopItems;
using Core.Domain.Identity;

namespace Core.Api.Controllers;

/// <summary>M6 shop products (contract "M6 Gym shop", feature key <c>gym.shop</c>). The list and detail are open to any member; create and update need <c>shop.manage</c>.</summary>
[ApiController]
[Route("api/v1/shop/items")]
[Authorize]
[GymModule(GymModuleTag.M6)]
public sealed class ShopItemsController(IMediator mediator) : ControllerBase
{
    /// <summary>Offset page of products, filter by category; shop.manage also sees inactive ones. Any member.</summary>
    [HttpGet]
    [ProducesResponseType<BaseResponse<Core.Application.Common.Paging.PagedResponse<ShopItemRowDto>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetItems(
        [FromQuery] int page = 1, [FromQuery] int pageSize = PageRequest.DefaultPageSize, [FromQuery] Guid? categoryId = null,
        CancellationToken cancellationToken = default) =>
        this.ToActionResult(await mediator.Send(new GetShopItemsQuery(categoryId, page, pageSize), cancellationToken));

    /// <summary>One product with description, available quantity and reservation settings. Any member.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetItem(Guid id, CancellationToken cancellationToken) =>
        this.ToActionResult(await mediator.Send(new GetShopItemQuery(id), cancellationToken));

    /// <summary>Create a product; the photo is an uploaded media asset.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create([FromBody] SaveShopItemRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new SaveShopItemCommand(null, request), cancellationToken));

    /// <summary>Update a product; it is switched off with isActive, never deleted.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.Policies.ShopManage)]
    [ProducesResponseType<BaseResponse<ShopItemDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveShopItemRequest request, CancellationToken cancellationToken)
        => this.ToActionResult(await mediator.Send(new SaveShopItemCommand(id, request), cancellationToken));
}
