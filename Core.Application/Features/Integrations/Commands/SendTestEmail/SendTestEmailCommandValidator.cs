using FluentValidation;

namespace Core.Application.Features.Integrations.Commands.SendTestEmail;

public sealed class SendTestEmailCommandValidator : AbstractValidator<SendTestEmailCommand>
{
    public SendTestEmailCommandValidator()
    {
        RuleFor(x => x.IntegrationId).NotEmpty().WithMessage("IntegrationId is required");
        RuleFor(x => x.To).NotEmpty().EmailAddress().WithMessage("A valid recipient email is required");

        // Subject and Body describe a hand-written message; a template (the shared code template or any
        // published one) supplies its own content.
        When(x => !x.UseCodeTemplate && string.IsNullOrWhiteSpace(x.TemplateAlias), () =>
        {
            RuleFor(x => x.Subject).NotEmpty().MaximumLength(200).WithMessage("Subject is required, at most 200 characters");
            RuleFor(x => x.Body).NotEmpty().MaximumLength(10000).WithMessage("Body is required, at most 10000 characters");
        });

        // A template send may still override the subject.
        RuleFor(x => x.Subject).MaximumLength(200).When(x => x.Subject is not null);

        When(x => !string.IsNullOrWhiteSpace(x.TemplateAlias), () =>
        {
            RuleFor(x => x.TemplateAlias!)
                .Matches("^[A-Za-z0-9_-]{1,100}$")
                .WithMessage("Template alias may only contain letters, digits, dash and underscore (max 100).");

            RuleFor(x => x.Variables)
                .Must(v => v is null || v.Count <= 50)
                .WithMessage("At most 50 template variables.")
                .Must(v => v is null || v.All(kv => kv.Key.Length is > 0 and <= 64 && kv.Value.Length <= 2000))
                .WithMessage("A variable name is 1 to 64 characters and its value at most 2000.");
        });
    }
}
