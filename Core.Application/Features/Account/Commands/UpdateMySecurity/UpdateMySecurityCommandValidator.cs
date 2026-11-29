using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Account.Commands.UpdateMySecurity;

public sealed class UpdateMySecurityCommandValidator : AbstractValidator<UpdateMySecurityCommand>
{
    public UpdateMySecurityCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        var policy = passwordPolicy.Value;

        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required")
            .WithPasswordPolicy(policy);

        RuleFor(x => x.ConfirmNewPassword)
            .NotEmpty().WithMessage("Confirm password is required")
            .Equal(x => x.NewPassword).WithMessage("Passwords do not match");
    }
}
