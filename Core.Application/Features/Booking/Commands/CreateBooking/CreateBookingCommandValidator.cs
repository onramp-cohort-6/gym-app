using FluentValidation;
using DomainBooking = Core.Domain.Bookings.Booking;

namespace Core.Application.Features.Booking.Commands.CreateBooking;

public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.Request.SessionId).NotEmpty();
        RuleFor(x => x.Request.Note).MaximumLength(DomainBooking.NoteMaxLength);
    }
}
