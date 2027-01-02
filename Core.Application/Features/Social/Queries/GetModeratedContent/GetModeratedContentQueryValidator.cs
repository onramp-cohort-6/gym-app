using FluentValidation;

namespace Core.Application.Features.Social.Queries.GetModeratedContent;

public sealed class GetModeratedContentQueryValidator : AbstractValidator<GetModeratedContentQuery>
{
    public GetModeratedContentQueryValidator()
    {
        // The query binder also accepts numbers, so a value outside the enum can arrive.
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
    }
}
