using FluentValidation;
using Core.Domain.Bookings;

namespace Core.Application.Features.Booking.Commands.AddCoachTimeOff;

public sealed class AddCoachTimeOffCommandValidator : AbstractValidator<AddCoachTimeOffCommand>
{
    public AddCoachTimeOffCommandValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(CoachTimeOff.ReasonMaxLength);
    }
}
