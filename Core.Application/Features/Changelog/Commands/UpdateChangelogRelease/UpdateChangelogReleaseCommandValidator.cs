using FluentValidation;

namespace Core.Application.Features.Changelog.Commands.UpdateChangelogRelease;

public sealed class UpdateChangelogReleaseCommandValidator : AbstractValidator<UpdateChangelogReleaseCommand>
{
    public UpdateChangelogReleaseCommandValidator()
    {
        RuleFor(x => x.ChangelogReleaseId)
            .NotEmpty().WithMessage("ChangelogReleaseId is required");

        RuleFor(x => x.Version)
            .MaximumLength(20).When(x => x.Version is not null)
            .WithMessage("Version must be at most 20 characters");
    }
}
