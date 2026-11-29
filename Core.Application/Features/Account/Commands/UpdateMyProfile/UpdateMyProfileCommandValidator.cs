using FluentValidation;

namespace Core.Application.Features.Account.Commands.UpdateMyProfile;

public sealed class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
{
    public UpdateMyProfileCommandValidator()
    {
        RuleFor(x => x.FirstName)
            .MaximumLength(100).When(x => x.FirstName is not null)
            .WithMessage("First name must be at most 100 characters");

        RuleFor(x => x.LastName)
            .MaximumLength(100).When(x => x.LastName is not null)
            .WithMessage("Last name must be at most 100 characters");

        // Birthday is sent by the native date input as YYYY-MM-DD. It must be a real calendar date
        // that is not in the future. It is stored in the same format, so it round-trips to the form.
        RuleFor(x => x.Birthday)
            .Must(BeAPastCalendarDate).When(x => x.Birthday is not null)
            .WithMessage("Birthday must be a real date in YYYY-MM-DD format, not in the future");

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(50).When(x => x.PhoneNumber is not null)
            .WithMessage("Phone number must be at most 50 characters");

        RuleFor(x => x.Gender)
            .IsInEnum().When(x => x.Gender is not null)
            .WithMessage("Gender must be Male or Female");
    }

    private static bool BeAPastCalendarDate(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var date)
        // One day of slack: the browser sends the date in the user's own timezone, which can already be
        // "tomorrow" in UTC for someone east of Greenwich around midnight.
        && date <= DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
}
