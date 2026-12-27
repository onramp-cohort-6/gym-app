using FluentValidation;

namespace Core.Application.Features.CheckIn.Commands.CreateCheckIn;

public sealed class CreateCheckInCommandValidator : AbstractValidator<CreateCheckInCommand>
{
    public CreateCheckInCommandValidator()
    {
        // A wrong token is a refused check-in (422 CheckIn.QrInvalid) and is saved as history; only an empty or
        // oversized value is a plain validation error.
        RuleFor(x => x.QrToken).NotEmpty().MaximumLength(256);

        // Both empty (location denied) or both sent and real; one of the two alone is a malformed request.
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithName("Location").WithMessage("Send both latitude and longitude, or neither.");
        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m).When(x => x.Longitude.HasValue);
    }
}
