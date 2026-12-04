using FluentValidation;

namespace Core.Application.Features.Auth.Queries.GetMfaResetStatus;

public sealed class GetMfaResetStatusQueryValidator : AbstractValidator<GetMfaResetStatusQuery>
{
    public GetMfaResetStatusQueryValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("The cancel link is incomplete.")
            .MaximumLength(200);
    }
}
