using FluentValidation;

namespace Core.Application.Features.Gyms.Commands.JoinGymByCode;

public sealed class JoinGymByCodeCommandValidator : AbstractValidator<JoinGymByCodeCommand>
{
    public JoinGymByCodeCommandValidator()
    {
        // The same generic outcome as an unknown code is not possible for an empty or oversized value, so it is a plain 422.
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
    }
}
