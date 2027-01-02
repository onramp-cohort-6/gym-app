using FluentValidation;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Chat.Queries.ListPartnerRequests;

public sealed class ListPartnerRequestsQueryValidator : AbstractValidator<ListPartnerRequestsQuery>
{
    public ListPartnerRequestsQueryValidator()
    {
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
    }
}
