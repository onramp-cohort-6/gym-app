using FluentValidation;

namespace Core.Application.Features.Platform.Commands.SetMfaChannel;

public sealed class SetMfaChannelCommandValidator : AbstractValidator<SetMfaChannelCommand>
{
    public SetMfaChannelCommandValidator()
    {
        RuleFor(x => x.Channel).IsInEnum();
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.RetireDays).InclusiveBetween(1, 90);
    }
}
