using FluentValidation;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Chat.Queries.GetConversations;

public sealed class GetConversationsQueryValidator : AbstractValidator<GetConversationsQuery>
{
    public GetConversationsQueryValidator()
    {
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
        RuleFor(x => x.Take)
            .InclusiveBetween(1, CursorPage<object>.MaxTake).When(x => x.Take is not null)
            .WithMessage("Take must be between 1 and 50.");
    }
}
