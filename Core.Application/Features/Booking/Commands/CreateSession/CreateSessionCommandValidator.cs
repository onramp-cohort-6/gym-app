using FluentValidation;

namespace Core.Application.Features.Booking.Commands.CreateSession;

public sealed class CreateSessionCommandValidator : AbstractValidator<CreateSessionCommand>
{
    public CreateSessionCommandValidator()
    {
        RuleFor(x => x.Request.ServiceId).NotEmpty();
        RuleFor(x => x.Request.Capacity).GreaterThan(0).When(x => x.Request.Capacity is not null);
        RuleFor(x => x.Request.RepeatUntil).GreaterThanOrEqualTo(x => x.Request.LocalDate).When(x => x.Request.RepeatUntil is not null)
            .WithMessage("The series cannot end before its first session.");
    }
}
