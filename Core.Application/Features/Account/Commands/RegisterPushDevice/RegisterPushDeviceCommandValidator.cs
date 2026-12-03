using FluentValidation;
using Core.Domain.Identity;

namespace Core.Application.Features.Account.Commands.RegisterPushDevice;

public sealed class RegisterPushDeviceCommandValidator : AbstractValidator<RegisterPushDeviceCommand>
{
    public RegisterPushDeviceCommandValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Token is required")
            .MaximumLength(RegisterPushDeviceCommandHandler.MaxTokenLength).WithMessage("Token must be at most 512 characters")
            .Must(t => t is null || !t.Any(char.IsWhiteSpace)).WithMessage("Token must not contain spaces");

        RuleFor(x => x.Platform)
            .Must(PushPlatforms.IsKnown).WithMessage("Platform must be one of: web, android, ios");

        RuleFor(x => x.Name)
            .MaximumLength(100).When(x => x.Name is not null)
            .WithMessage("Name must be at most 100 characters");
    }
}
