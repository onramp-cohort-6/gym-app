using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Account.Commands.ChangeInitialCredentials;

public sealed class ChangeInitialCredentialsCommandValidator : AbstractValidator<ChangeInitialCredentialsCommand>
{
    public ChangeInitialCredentialsCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        var policy = passwordPolicy.Value;

        RuleFor(x => x.NewEmail)
            .NotEmpty().WithMessage("New email is required")
            .EmailAddress().WithMessage("A valid email address is required");

        RuleFor(x => x.NewUsername)
            .NotEmpty().WithMessage("New username is required")
            .MaximumLength(100).WithMessage("New username must be at most 100 characters")
            .MustBeValidUsername();

        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required")
            .WithPasswordPolicy(policy);
    }
}
