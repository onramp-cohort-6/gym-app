using FluentValidation;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands;

/// <summary>A command that carries the body of <c>POST /services</c> or <c>PUT /services/{id}</c>.</summary>
public interface ISaveServiceCommand
{
    SaveServiceRequest Service { get; }
}

/// <summary>The rules both save commands share. Field errors are named after the body's fields.</summary>
public abstract class SaveServiceValidator<T> : AbstractValidator<T>
    where T : ISaveServiceCommand
{
    public const int MaxDurationMinutes = 1440;
    public const int MaxCapacity = 1000;
    public const decimal MaxPrice = 99_999_999.99m;

    protected SaveServiceValidator()
    {
        RuleFor(x => x.Service.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("A name is required.")
            .Must(name => name is null || name.Trim().Length <= Core.Domain.Bookings.Service.NameMaxLength)
            .WithMessage($"The name must be at most {Core.Domain.Bookings.Service.NameMaxLength} characters.")
            .OverridePropertyName("Name");
        RuleFor(x => x.Service.Kind).IsInEnum().OverridePropertyName("Kind");
        RuleFor(x => x.Service.Description)
            .Must(text => text is null || text.Trim().Length <= Core.Domain.Bookings.Service.DescriptionMaxLength)
            .WithMessage($"The description must be at most {Core.Domain.Bookings.Service.DescriptionMaxLength} characters.")
            .OverridePropertyName("Description");
        RuleFor(x => x.Service.DurationMinutes).InclusiveBetween(1, MaxDurationMinutes).OverridePropertyName("DurationMinutes");
        RuleFor(x => x.Service.DefaultCapacity).InclusiveBetween(1, MaxCapacity).OverridePropertyName("DefaultCapacity");
        RuleFor(x => x.Service.Price)
            .Must(price => price is null || (price >= 0 && price <= MaxPrice && decimal.Round(price.Value, 2) == price.Value))
            .WithMessage("The price must be 0 or more, with at most 2 decimals.")
            .OverridePropertyName("Price");
    }
}
