using FluentValidation;
using Core.Application.Features.Booking.Contracts;

namespace Core.Application.Features.Booking.Commands;

/// <summary>A command that carries the body of <c>POST /spaces</c> or <c>PUT /spaces/{id}</c>.</summary>
public interface ISaveSpaceCommand
{
    SaveSpaceRequest Space { get; }
}

/// <summary>The field rules both save commands share. The hours are checked by the handler, which answers 422 <c>Space.InvalidHours</c>.</summary>
public abstract class SaveSpaceValidator<T> : AbstractValidator<T>
    where T : ISaveSpaceCommand
{
    public const int MaxConcurrentSessions = 100;
    public const int MaxSlotMinutes = 1440;

    protected SaveSpaceValidator()
    {
        RuleFor(x => x.Space.Name)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage("A name is required.")
            .Must(name => name is null || name.Trim().Length <= Core.Domain.Bookings.Space.NameMaxLength)
            .WithMessage($"The name must be at most {Core.Domain.Bookings.Space.NameMaxLength} characters.")
            .OverridePropertyName("Name");
        RuleFor(x => x.Space.ConcurrentSessions).InclusiveBetween(1, MaxConcurrentSessions).OverridePropertyName("ConcurrentSessions");
        RuleFor(x => x.Space.SlotMinutes)
            .Must(minutes => minutes is null || (minutes >= 5 && minutes <= MaxSlotMinutes))
            .WithMessage($"The slot length must be empty or 5 to {MaxSlotMinutes} minutes.")
            .OverridePropertyName("SlotMinutes");
    }
}
