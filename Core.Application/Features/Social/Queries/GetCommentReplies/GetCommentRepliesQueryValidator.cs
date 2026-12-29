using FluentValidation;
using Core.Application.Common.Paging;

namespace Core.Application.Features.Social.Queries.GetCommentReplies;

public sealed class GetCommentRepliesQueryValidator : AbstractValidator<GetCommentRepliesQuery>
{
    public GetCommentRepliesQueryValidator()
    {
        RuleFor(x => x.Cursor)
            .Must(cursor => string.IsNullOrEmpty(cursor) || CursorCodec.TryDecode(cursor, out _, out _))
            .WithMessage("The cursor is not valid.");
    }
}
