using FluentValidation;
using Core.Application.Features.Shop.Contracts;

namespace Core.Application.Features.Shop.Commands.CreateShopReservation;

public sealed class CreateShopReservationCommandValidator : AbstractValidator<CreateShopReservationCommand>
{
    public CreateShopReservationCommandValidator()
    {
        RuleFor(x => x.Request.ItemId).NotEmpty();
        RuleFor(x => x.Request.Quantity).GreaterThanOrEqualTo(1);
        RuleFor(x => x.Request.PayWith).IsInEnum();
    }
}
