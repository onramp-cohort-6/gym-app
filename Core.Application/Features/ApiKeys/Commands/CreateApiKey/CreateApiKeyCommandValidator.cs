using FluentValidation;
using Core.Domain.Identity;

namespace Core.Application.Features.ApiKeys.Commands.CreateApiKey;

public sealed class CreateApiKeyCommandValidator : AbstractValidator<CreateApiKeyCommand>
{
    public const int MaxExpiryDays = 730;

    public CreateApiKeyCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);

        RuleFor(x => x.Scopes)
            .NotNull()
            .Must(s => s is { Count: > 0 }).WithMessage("Choose at least one scope.");
        RuleForEach(x => x.Scopes)
            .Must(ApiKeyScopes.IsAllowed).WithMessage("'{PropertyValue}' is not a scope an API key can have.");

        RuleFor(x => x.ExpiresInDays)
            .InclusiveBetween(1, MaxExpiryDays)
            .When(x => x.ExpiresInDays is not null);
    }
}
