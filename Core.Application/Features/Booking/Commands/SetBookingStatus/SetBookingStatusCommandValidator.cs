using FluentValidation;
using DomainBooking = Core.Domain.Bookings.Booking;

namespace Core.Application.Features.Booking.Commands.SetBookingStatus;

public sealed class SetBookingStatusCommandValidator : AbstractValidator<SetBookingStatusCommand>
{
    public SetBookingStatusCommandValidator()
    {
        RuleFor(x => x.Request.Status).IsInEnum();
        RuleFor(x => x.Request.Note).MaximumLength(DomainBooking.NoteMaxLength);
    }
}
