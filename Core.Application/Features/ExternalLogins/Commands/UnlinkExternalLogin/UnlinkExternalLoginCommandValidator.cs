using FluentValidation;

namespace Core.Application.Features.ExternalLogins.Commands.UnlinkExternalLogin;

public sealed class UnlinkExternalLoginCommandValidator : AbstractValidator<UnlinkExternalLoginCommand>
{
    public UnlinkExternalLoginCommandValidator()
    {
        RuleFor(x => x.Provider).NotEmpty().MaximumLength(32);
    }
}
