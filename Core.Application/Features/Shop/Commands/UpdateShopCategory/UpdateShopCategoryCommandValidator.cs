using FluentValidation;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.UpdateShopCategory;

public sealed class UpdateShopCategoryCommandValidator : AbstractValidator<UpdateShopCategoryCommand>
{
    public UpdateShopCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(ShopCategory.NameMaxLength);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
