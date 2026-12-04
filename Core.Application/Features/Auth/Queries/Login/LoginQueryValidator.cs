using FluentValidation;

namespace Core.Application.Features.Auth.Queries.Login;

public sealed class LoginQueryValidator : AbstractValidator<LoginQuery>
{
    public LoginQueryValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().When(x => string.IsNullOrWhiteSpace(x.Identifier))
            .WithMessage("Email, username or phone number is required");

        RuleFor(x => x.Email).MaximumLength(256).WithMessage("Email, username or phone number is too long");
        RuleFor(x => x.Identifier).MaximumLength(256).WithMessage("Email, username or phone number is too long");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required")
            .MaximumLength(256).WithMessage("Password is too long");
    }
}
