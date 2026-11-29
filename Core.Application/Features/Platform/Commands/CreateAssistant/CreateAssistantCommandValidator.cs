using FluentValidation;
using Microsoft.Extensions.Options;
using Core.Application.Common.Options;
using Core.Application.Common.Validation;

namespace Core.Application.Features.Platform.Commands.CreateAssistant;

public sealed class CreateAssistantCommandValidator : AbstractValidator<CreateAssistantCommand>
{
    public CreateAssistantCommandValidator(IOptions<PasswordPolicyOptions> passwordPolicy)
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required unless a username is given")
            .When(x => string.IsNullOrWhiteSpace(x.Username));
        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("A valid email is required")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Username).MustBeValidUsername();
        RuleFor(x => x.Password).NotEmpty().WithPasswordPolicy(passwordPolicy.Value);
    }
}
