using FluentValidation;

namespace Core.Application.Features.Gyms.Commands.RejectJoin;

public sealed class RejectJoinCommandValidator : AbstractValidator<RejectJoinCommand>
{
    public RejectJoinCommandValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(200);
    }
}
