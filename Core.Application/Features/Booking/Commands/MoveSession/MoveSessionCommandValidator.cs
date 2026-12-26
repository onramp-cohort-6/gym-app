using FluentValidation;

namespace Core.Application.Features.Booking.Commands.MoveSession;

public sealed class MoveSessionCommandValidator : AbstractValidator<MoveSessionCommand>
{
    public MoveSessionCommandValidator()
    {
        RuleFor(x => x.Request.Capacity).GreaterThan(0).When(x => x.Request.Capacity is not null);
    }
}
