using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Auth.Commands.ResetPasswordWithCode;

public sealed class ResetPasswordWithCodeCommandValidator : AbstractValidator<ResetPasswordWithCodeCommand>
{
    public ResetPasswordWithCodeCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        var policy = passwordPolicy.Value;

        RuleFor(x => x.Identifier).NotEmpty().MaximumLength(256);

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Enter the code from the email.")
            .Matches(@"^\d{6}$").WithMessage("The code is 6 digits.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Password is required")
            .WithPasswordPolicy(policy);
    }
}
