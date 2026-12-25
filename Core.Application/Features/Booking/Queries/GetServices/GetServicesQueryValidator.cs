using FluentValidation;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Booking.Queries.GetServices;

public sealed class GetServicesQueryValidator : AbstractValidator<GetServicesQuery>
{
    public GetServicesQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
    }
}
