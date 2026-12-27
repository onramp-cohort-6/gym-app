using FluentValidation;
using Core.Domain.Shop;

namespace Core.Application.Features.Shop.Commands.CreateShopCategory;

public sealed class CreateShopCategoryCommandValidator : AbstractValidator<CreateShopCategoryCommand>
{
    public CreateShopCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(ShopCategory.NameMaxLength);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
