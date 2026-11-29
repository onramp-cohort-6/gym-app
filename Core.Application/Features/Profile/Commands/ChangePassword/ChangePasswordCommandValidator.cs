using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Profile.Commands.ChangePassword;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        var policy = passwordPolicy.Value;

        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required")
            .WithPasswordPolicy(policy);
    }
}
