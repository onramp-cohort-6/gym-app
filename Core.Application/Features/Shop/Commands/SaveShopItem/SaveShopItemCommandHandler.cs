using MediatR;
using Core.Application.Common;
using Core.Application.Common.Interfaces;
using Core.Application.Common.Interfaces.Repositories;
using Core.Application.Features.Shop.Contracts;
using Core.Domain.Media;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.SaveShopItem;

public sealed class SaveShopItemCommandHandler(
    ICallerContextService callerContextService,
    IShopRepository shop,
    IMediaUrlResolver mediaUrls,
    IActivityLogService activityLogService) : IRequestHandler<SaveShopItemCommand, Result<ShopItemDto>>
{
    public async Task<Result<ShopItemDto>> Handle(SaveShopItemCommand request, CancellationToken cancellationToken)
    {
        var callerResult = await callerContextService.GetAsync(cancellationToken);
        if (!callerResult.IsSuccess)
            return Result<ShopItemDto>.Failure(callerResult.Error);
        var caller = callerResult.Value!;
        var body = request.Item;

        ShopItem? item = null;
        if (request.Id is { } id)
        {
            item = await shop.GetItemAsync(id, cancellationToken);
            if (item is null)
                return Result<ShopItemDto>.Failure(Error.NotFound("Shop.ItemNotFound", "Product not found."));
        }

        if (await shop.GetCategoryAsync(body.CategoryId, cancellationToken) is null)
            return Result<ShopItemDto>.Failure(Error.NotFound("Shop.CategoryNotFound", "Category not found."));

        MediaAsset? photo = null;
        if (body.MediaAssetId is { } mediaId)
        {
            photo = await shop.GetUsableImageAsync(mediaId, cancellationToken);
            if (photo is null)
                return Result<ShopItemDto>.Failure(Error.NotFound("Media.NotFound", "Image not found."));
        }

        var isNew = item is null;
        item ??= new ShopItem { Id = Guid.NewGuid(), WorkspaceId = caller.WorkspaceId };
        item.CategoryId = body.CategoryId;
        item.Name = body.Name.Trim();
        item.Description = string.IsNullOrWhiteSpace(body.Description) ? null : body.Description.Trim();
        item.MediaAssetId = body.MediaAssetId;
        item.Price = body.Price;
        item.PointsPrice = body.PointsPrice;
        item.TrackStock = body.TrackStock;
        item.StockQuantity = body.TrackStock ? body.StockQuantity : null;
        item.MaxPerReservation = body.MaxPerReservation;
        item.ReservationValidHours = body.ReservationValidHours;
        item.MemberMayCancel = body.MemberMayCancel;
        item.IsActive = body.IsActive;
        if (isNew)
            shop.Add(item);
        await shop.SaveChangesAsync(cancellationToken);

        await activityLogService.LogAsync(caller.UserId, caller.WorkspaceId, "ShopItem", item.Id, isNew ? "Created" : "Updated", null, cancellationToken);

        var photoUrl = photo is null ? null : await mediaUrls.GetUrlAsync(photo, cancellationToken);
        return Result<ShopItemDto>.Success(ToDto(item, photoUrl));
    }

    public static ShopItemDto ToDto(ShopItem item, string? photoUrl) => new(
        item.Id, item.CategoryId, item.Name, photoUrl, item.Price, item.PointsPrice,
        IsInStock: !item.TrackStock || item.StockQuantity > 0, item.IsActive, item.Description,
        AvailableQuantity: item.TrackStock ? item.StockQuantity : null,
        item.MaxPerReservation, item.ReservationValidHours, item.MemberMayCancel, item.MediaAssetId, item.TrackStock, item.StockQuantity);
}
