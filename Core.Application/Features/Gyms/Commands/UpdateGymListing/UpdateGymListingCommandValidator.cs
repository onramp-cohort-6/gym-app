using FluentValidation;

namespace Core.Application.Features.Gyms.Commands.UpdateGymListing;

public sealed class UpdateGymListingCommandValidator : AbstractValidator<UpdateGymListingCommand>
{
    public const int MaxAreaLength = 100;

    public UpdateGymListingCommandValidator()
    {
        RuleFor(x => x.Listing).NotNull();
        When(x => x.Listing is not null, () =>
        {
            RuleFor(x => x.Listing.IsListed).NotNull().WithMessage("isListed is required (true or false).");
            RuleFor(x => x.Listing.ShowPhone).NotNull().WithMessage("showPhone is required (true or false).");

            // Refused, never dropped: hours and amenities get their storage in M1.21-C (#605), which replaces these rules.
            RuleFor(x => x.Listing.OpeningHours)
                .NotNull().WithMessage("openingHours is required.")
                .Must(v => v is null || v.Count == 0).WithMessage("Opening hours cannot be saved yet; send an empty array.");
            RuleFor(x => x.Listing.Amenities)
                .NotNull().WithMessage("amenities is required.")
                .Must(v => v is null || v.Count == 0).WithMessage("Amenities cannot be saved yet; send an empty array.");

            // The same limits as gym settings, which edits the same columns.
            RuleFor(x => x.Listing.Description).MaximumLength(2000);
            RuleFor(x => x.Listing.Address).MaximumLength(500);
            RuleFor(x => x.Listing.Area).MaximumLength(MaxAreaLength);
            RuleFor(x => x.Listing.Latitude).InclusiveBetween(-90m, 90m).When(x => x.Listing.Latitude is not null);
            RuleFor(x => x.Listing.Longitude).InclusiveBetween(-180m, 180m).When(x => x.Listing.Longitude is not null);
            RuleFor(x => x.Listing)
                .Must(v => (v.Latitude is null) == (v.Longitude is null))
                .WithMessage("Latitude and longitude are set together or not at all.");
        });
    }
}
