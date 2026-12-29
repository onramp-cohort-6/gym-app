using FluentValidation;

namespace Core.Application.Features.Gyms.Commands.SendJoinRequest;

public sealed class SendJoinRequestCommandValidator : AbstractValidator<SendJoinRequestCommand>
{
    public SendJoinRequestCommandValidator()
    {
        RuleFor(x => x.GymId).NotEmpty();
    }
}
