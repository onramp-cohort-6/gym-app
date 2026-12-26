using FluentValidation;

namespace Core.Application.Features.Booking.Commands.ReplaceCoachAvailability;

public sealed class ReplaceCoachAvailabilityCommandValidator : AbstractValidator<ReplaceCoachAvailabilityCommand>
{
    public ReplaceCoachAvailabilityCommandValidator()
    {
        RuleFor(x => x.Weekly).NotNull().Must(w => w is null || w.Count <= 100).WithMessage("At most 100 blocks.");
        RuleForEach(x => x.Weekly).NotNull().ChildRules(slot => slot.RuleFor(s => s.DayOfWeek).IsInEnum());
    }
}
