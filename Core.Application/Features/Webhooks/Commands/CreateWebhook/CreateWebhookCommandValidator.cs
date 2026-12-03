using FluentValidation;
using Core.Application.Common.Webhooks;

namespace Core.Application.Features.Webhooks.Commands.CreateWebhook;

public sealed class CreateWebhookCommandValidator : AbstractValidator<CreateWebhookCommand>
{
    public CreateWebhookCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Url).NotEmpty().MaximumLength(2048);
        RuleFor(x => x.EventTypes).NotNull().Must(e => e is { Count: > 0 })
            .WithMessage("Choose at least one event type.");
        RuleForEach(x => x.EventTypes).Must(WebhookEventCatalog.IsKnown)
            .WithMessage("'{PropertyValue}' is not a known event type.");
    }
}
