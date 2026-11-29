using System.Text.Json;
using FluentValidation;

namespace Core.Application.Features.Integrations.Commands.UpdateAppIntegration;

public sealed class UpdateAppIntegrationCommandValidator : AbstractValidator<UpdateAppIntegrationCommand>
{
    public UpdateAppIntegrationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Id is required");

        RuleFor(x => x.Name)
            .MaximumLength(200).When(x => x.Name is not null)
            .WithMessage("Name must be at most 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(1000).When(x => x.Description is not null)
            .WithMessage("Description must be at most 1000 characters");

        RuleFor(x => x.Category)
            .MaximumLength(100).When(x => x.Category is not null)
            .WithMessage("Category must be at most 100 characters");

        RuleFor(x => x.Secret)
            .MaximumLength(2000).When(x => x.Secret is not null)
            .WithMessage("Secret must be at most 2000 characters");

        RuleFor(x => x.SettingsJson)
            .Must(BeValidJsonObject).When(x => x.SettingsJson is not null)
            .WithMessage("SettingsJson must be a valid JSON object");
    }

    private static bool BeValidJsonObject(string? json)
    {
        if (json is null) return true;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
