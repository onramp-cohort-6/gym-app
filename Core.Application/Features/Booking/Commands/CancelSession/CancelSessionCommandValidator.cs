using FluentValidation;
using DomainBooking = Core.Domain.Bookings.Booking;

namespace Core.Application.Features.Booking.Commands.CancelSession;

public sealed class CancelSessionCommandValidator : AbstractValidator<CancelSessionCommand>
{
    public CancelSessionCommandValidator()
    {
        RuleFor(x => x.Request.Reason).MaximumLength(DomainBooking.NoteMaxLength);
    }
}
