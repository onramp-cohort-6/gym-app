using FluentValidation;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Shop.Queries.GetMyShopReservations;

public sealed class GetMyShopReservationsQueryValidator : AbstractValidator<GetMyShopReservationsQuery>
{
    public GetMyShopReservationsQueryValidator()
    {
        RuleFor(x => x.View).IsInEnum();
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
    }
}
