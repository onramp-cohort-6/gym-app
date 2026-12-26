using FluentValidation;

namespace Core.Application.Features.Gyms.MyProfile.UpdateMyMemberProfile;

public sealed class UpdateMyMemberProfileCommandValidator : AbstractValidator<UpdateMyMemberProfileCommand>
{
    public const int MaxPreferredTimes = 21;

    private static readonly DateOnly EarliestBirthDate = new(1900, 1, 1);

    public UpdateMyMemberProfileCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Bio).MaximumLength(2000);
        RuleFor(x => x.Goals).MaximumLength(2000);
        RuleFor(x => x.ExperienceLevel).IsInEnum();
        RuleFor(x => x.Gender).IsInEnum();

        // One day of slack: the phone's date can already be tomorrow in UTC.
        RuleFor(x => x.DateOfBirth)
            .Must(date => date is null
                || (date >= EarliestBirthDate && date <= DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime).AddDays(1)))
            .WithMessage("Date of birth must be between 1900 and today.");

        RuleFor(x => x.PreferredTimes)
            .Cascade(CascadeMode.Stop)
            .Must(slots => slots is null || slots.Count <= MaxPreferredTimes)
            .WithMessage($"At most {MaxPreferredTimes} preferred times.")
            .Must(slots => slots is null || slots.All(s => s is not null && Enum.IsDefined(s.Day) && s.From < s.To))
            .WithMessage("Each preferred time needs a day, and its start must be before its end.")
            .Must(slots => slots is null || slots.Distinct().Count() == slots.Count)
            .WithMessage("A preferred time is listed twice.");
    }
}
