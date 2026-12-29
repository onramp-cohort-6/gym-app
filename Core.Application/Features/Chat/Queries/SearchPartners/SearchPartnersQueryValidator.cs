using FluentValidation;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Chat.Queries.SearchPartners;

public sealed class SearchPartnersQueryValidator : AbstractValidator<SearchPartnersQuery>
{
    public SearchPartnersQueryValidator()
    {
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.Goal).MaximumLength(100);
    }
}
