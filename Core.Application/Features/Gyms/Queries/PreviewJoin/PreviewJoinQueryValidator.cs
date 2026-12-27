using FluentValidation;

namespace Core.Application.Features.Gyms.Queries.PreviewJoin;

public sealed class PreviewJoinQueryValidator : AbstractValidator<PreviewJoinQuery>
{
    public PreviewJoinQueryValidator()
    {
        // Same rule as the join itself.
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
    }
}
