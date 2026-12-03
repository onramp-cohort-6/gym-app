using FluentValidation;

namespace Core.Application.Features.Workspaces.Commands.UpdateWorkspaceSettings;

public sealed class UpdateWorkspaceSettingsCommandValidator : AbstractValidator<UpdateWorkspaceSettingsCommand>
{
    public UpdateWorkspaceSettingsCommandValidator()
    {
        RuleFor(x => x.DisplayName)
            .Must(v => (WorkspaceSettingsRules.NormalizeText(v)?.Length ?? 0) <= WorkspaceSettingsRules.DisplayNameMaxLength)
            .WithMessage($"Display name must not exceed {WorkspaceSettingsRules.DisplayNameMaxLength} characters.");

        RuleFor(x => x.TimeZone)
            .Must(WorkspaceSettingsRules.IsValidTimeZone)
            .WithMessage("Time zone must be a valid IANA time zone id, for example 'Asia/Beirut' or 'UTC'.");

        RuleFor(x => x.Currency)
            .Must(WorkspaceSettingsRules.IsValidCurrency)
            .WithMessage("Currency must be a three-letter ISO 4217 code, for example 'USD'.");
    }
}
