using FluentValidation;

namespace Core.Application.Features.Shop.Queries.GetShopReservations;

public sealed class GetShopReservationsQueryValidator : AbstractValidator<GetShopReservationsQuery>
{
    public GetShopReservationsQueryValidator() => RuleFor(x => x.Status).IsInEnum().When(x => x.Status is not null);
}
