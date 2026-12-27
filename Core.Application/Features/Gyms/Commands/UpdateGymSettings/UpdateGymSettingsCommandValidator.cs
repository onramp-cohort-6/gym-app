using FluentValidation;

namespace Core.Application.Features.Gyms.Commands.UpdateGymSettings;

public sealed class UpdateGymSettingsCommandValidator : AbstractValidator<UpdateGymSettingsCommand>
{
    public const int MinRadiusMeters = 25;
    public const int MaxRadiusMeters = 1000;
    public const int MaxCancelWindowHours = 168;
    public const int MaxPartnerRequestExpiryDays = 30;
    public const int MaxDeclineWaitDays = 90;

    public UpdateGymSettingsCommandValidator()
    {
        RuleFor(x => x.Settings).NotNull();
        When(x => x.Settings is not null, () =>
        {
            RuleFor(x => x.Settings.JoinRequiresApproval).NotNull()
                .WithMessage("joinRequiresApproval is required (true or false).");
            RuleFor(x => x.Settings.BookingCancelWindowHours).InclusiveBetween(0, MaxCancelWindowHours);
            RuleFor(x => x.Settings.PartnerRequestExpiryDays).InclusiveBetween(1, MaxPartnerRequestExpiryDays);
            RuleFor(x => x.Settings.DeclineWaitDays).InclusiveBetween(0, MaxDeclineWaitDays);
            RuleFor(x => x.Settings.Address).MaximumLength(500);
            RuleFor(x => x.Settings.Phone).MaximumLength(50);
            RuleFor(x => x.Settings.Description).MaximumLength(2000);
            RuleFor(x => x.Settings.Latitude).InclusiveBetween(-90m, 90m).When(x => x.Settings.Latitude is not null);
            RuleFor(x => x.Settings.Longitude).InclusiveBetween(-180m, 180m).When(x => x.Settings.Longitude is not null);
            RuleFor(x => x.Settings)
                .Must(v => (v.Latitude is null) == (v.Longitude is null))
                .WithMessage("Latitude and longitude are set together or not at all.");
        });
    }
}
