using FluentValidation;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.SaveShopItem;

public sealed class SaveShopItemCommandValidator : AbstractValidator<SaveShopItemCommand>
{
    /// <summary>Upper bounds are not in the ER doc; they only keep numbers sane (a month of valid hours, 100 per reservation).</summary>
    public const int MaxPerReservationLimit = 100;
    public const int ReservationValidHoursLimit = 720;

    public SaveShopItemCommandValidator()
    {
        RuleFor(x => x.Item.Name).NotEmpty().MaximumLength(ShopItem.NameMaxLength);
        RuleFor(x => x.Item.Description).MaximumLength(ShopItem.DescriptionMaxLength);
        RuleFor(x => x.Item.Price).InclusiveBetween(0m, 1_000_000m).PrecisionScale(18, 2, false);
        RuleFor(x => x.Item.PointsPrice).GreaterThan(0).When(x => x.Item.PointsPrice.HasValue);
        RuleFor(x => x.Item.StockQuantity).GreaterThanOrEqualTo(0).When(x => x.Item.StockQuantity.HasValue);
        RuleFor(x => x.Item.StockQuantity).NotNull().When(x => x.Item.TrackStock)
            .WithMessage("Set the stock quantity when stock is tracked.");
        RuleFor(x => x.Item.MaxPerReservation).InclusiveBetween(1, MaxPerReservationLimit);
        RuleFor(x => x.Item.ReservationValidHours).InclusiveBetween(1, ReservationValidHoursLimit);
    }
}
